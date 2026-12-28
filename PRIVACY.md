# Privacy promise

WT Mouse Aim is a hobby project made by one person ([cosistra](https://github.com/cosistra)). This page says why the mod asks for usage
stats and what is promised about them. The exact list of what is sent is in the README, under
[What the mod counts](README.md#what-the-mod-counts).

## Why we ask

The mod has to fly every aircraft in the game, and many from other mods, on computers we never see. Most problems are never reported:
people switch the mod off and move on. The stats exist to find where the mod fails and to fix it. The first bug found this way was a player
whose mouse did nothing at all, and who had not told anyone. It was fixed in 1.2.3.

They answer three questions: what breaks, on which aircraft, and did the fix help.

## The plan

- **Usage stats** show where to look: which aircraft wobble, which errors appear, on which systems, after which update. The list of other mods
  is there because some of them turn an aircraft into a boat or a tank, which this mod was never meant to steer.
- **Flight samples** show what happened: 20 seconds of stick, aim and movement around a wobble or a miss. We fly the same thing again with our test
  drones, change the flight model, and fly it once more to see that it is gone.
- Whatever stops being useful stops being collected.

## What we promise

1. **Nothing without your consent.** The mod asks in the main menu and sends nothing until you press Yes. The question lists what a Yes
   sends. Two parts of it, more detail and flight samples, have a tick of their own; they start ticked, and you can untick them. No is a fine answer:
   the mod works the same.
2. **New data needs a new yes.** If a later version wants to send something that is not on the list you agreed to, it asks you first.
3. **We do not want to know who you are.** No name, Steam ID, server, mission, chat, key bindings or files, and never where
   or when you flew. Your messages carry a random
   number that the mod makes when you say yes. It is connected to nothing else.
4. **Only to improve this mod.** The data is never sold, never used for advertising and never passed on. Totals over all players, such as
   the number of players or hours flown, may be published.
5. **You can stop at any time,** and have what was sent deleted. See below.
6. **You can check all of it.** Every message is written to your own log before it is sent, and the code is public.

## The formal part

- **Is it anonymous?** We cannot tell from it who you are. But the random number ties your own sessions together, and the
  EU's data protection law (GDPR) calls that *pseudonymous*, not anonymous. So we treat it as personal data and follow the GDPR's rules for it.
- **What could still give you away:** a list of mods that nobody else runs. We do not look for that, and mod versions are not sent.
- **Legal basis:** your consent, which you can withdraw at any time with the same ease.
- **Where it is stored:** at [PostHog](https://posthog.com/docs/privacy), in its EU region. PostHog stores it for us, as our
  service provider. The project is set to discard IP addresses.
- **Before 1.2.3** the messages held the game's full version text, which mod loaders extend with codes and names of other mods. Since 1.2.3
  only the number is sent.
- **How long:** one year, then PostHog deletes it. Only totals are kept longer.
- **Who can read it:** the mod's author.

## Your rights

- **Stop:** F1 > Mouse Aim > Share more detail or Share flight samples for one of them, Share usage stats for everything. The last also deletes the random number from your computer.
- **See or delete what was sent:** open an [issue](https://github.com/cosistra/wt-mouse-aim/issues) with the number from
  `BepInEx/config/wtmouseaim-usage-id.txt`. Copy it before you switch the stats off: without it, nobody can find your data, us included.
- **Complain:** you can contact the data protection authority of your country.
