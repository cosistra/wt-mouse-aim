# Lifetime tally

The numbers that outlive PostHog, which deletes events after one year on the free plan. One row per month, totals only, no IDs.
Refresh with each release: run the two queries, overwrite the current month and any month since the last refresh, and leave older rows alone.

| month | new players | of them flew | sessions | hours flown | aircraft types |
|---|---|---|---|---|---|
| 2026-12 (from the 23rd) | 333 | 214 | 1873 | 475.1 | 192 |
| 2027-01 | 13 | 4 | 157 | 60.1 | 88 |
| **total** | **346** | **218** | **2030** | **535.2** | |

GitHub downloads, all releases together: **11,922** (2027-01-01). GitHub keeps this count itself; the row is here in case a release is ever deleted.

**What the numbers mean**
- Players are only those who said yes to the usage stats, from 1.1.0 on, so the real number is higher. The maintainer's own ID is left out.
- Turning the stats off deletes the ID. Whoever turns them on again counts as a new player.
- A download is not a player: updates count again, and so do mod managers.
- "Of them flew" is as of the last refresh of that month's row. Aircraft types include planes from other mods and cannot be added up over months.

**Queries** (PostHog, `execute-sql`; downloads: `gh api --paginate repos/cosistra/wt-mouse-aim/releases`)

```sql
SELECT toStartOfMonth(first_at) AS month, count() AS new_players, countIf(flew) AS of_them_flew
FROM (SELECT distinct_id, min(timestamp) AS first_at, max(length(JSONExtractKeys(ifNull(toString(properties.minutesFlown), '{}'))) > 0) AS flew
      FROM events WHERE timestamp > now() - INTERVAL 365 DAY AND event IN ('session', 'joined')
        AND distinct_id NOT LIKE '<own id>%' AND distinct_id NOT LIKE 'setup-te%' GROUP BY distinct_id)
GROUP BY month ORDER BY month

SELECT s.month AS month, s.sessions AS sessions, round(m.minutes / 60, 1) AS hours, m.aircraft AS aircraft_types
FROM (SELECT toStartOfMonth(timestamp) AS month, count() AS sessions FROM events
      WHERE timestamp > now() - INTERVAL 365 DAY AND event = 'session'
        AND distinct_id NOT LIKE '<own id>%' AND distinct_id NOT LIKE 'setup-te%' GROUP BY month) AS s
LEFT JOIN (SELECT month, sum(toFloat(kv.2)) AS minutes, uniq(kv.1) AS aircraft
      FROM (SELECT toStartOfMonth(timestamp) AS month, arrayJoin(JSONExtractKeysAndValuesRaw(ifNull(toString(properties.minutesFlown), '{}'))) AS kv
            FROM events WHERE timestamp > now() - INTERVAL 365 DAY AND event = 'session'
              AND distinct_id NOT LIKE '<own id>%' AND distinct_id NOT LIKE 'setup-te%') GROUP BY month) AS m ON s.month = m.month
ORDER BY month
```

`<own id>` is the first 8 characters of `<game>/BepInEx/config/wtmouseaim-usage-id.txt`. After a year, "new players" also needs the old rows:
an ID whose first events are deleted looks new, so only ever write months that are less than a year old, and never a closed one.
