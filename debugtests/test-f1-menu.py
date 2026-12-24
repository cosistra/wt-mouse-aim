"""test-f1-menu.py: the public build's F1 menu, checked from Cfg.cs source (no game needed).

ConfigurationManager orders categories by FIRST APPEARANCE among the entries it shows (cm.cs
`originalCategoryOrder`), so the order of the bind statements IS the menu order. This asserts:
  1. every bind outside `#if HARNESS` carries a display tag: Ui(...), the shared Dev tag, or the reset
     button's own attributes (an untagged bind would show under its raw cfg section name);
  2. the player categories first appear in menu order, and all of them before the first Dev bind;
  3. every Dev bind's description starts with the `Internal` prefix.
Run: python debugtests/test-f1-menu.py
"""
import pathlib, re

src = (pathlib.Path(__file__).resolve().parent.parent / "Cfg.cs").read_text(encoding="utf-8")
body = src[src.index("public static void Bind(ConfigFile cf)"):src.index("_file = cf;")]
body = re.sub(r"#if HARNESS.*?#endif", "", body, flags=re.S)          # harness binds keep null tags

stmts = re.findall(r"^ {12}(\w+)\s*= cf\.Bind\((.*?\);)\s*$", body, flags=re.M | re.S)
assert len(stmts) > 80, f"parsed only {len(stmts)} binds; did the 12-space indent change?"

order, first_dev, ui = [], None, 0
for i, (field, text) in enumerate(stmts):
    if field == "ResetToDefaults":
        assert i == len(stmts) - 1, "the reset button must stay the last bind"
        continue
    m = re.search(r"Ui\((\w+),", text)
    if m:
        ui += 1
        if m.group(1) not in order:
            order.append(m.group(1))
    elif text.rstrip().endswith(", Dev));"):
        assert "Internal + " in text, f"{field}: Dev bind without the Internal tooltip prefix"
        first_dev = i if first_dev is None else first_dev
    else:
        raise AssertionError(f"{field}: no display tag (Ui(...) or Dev)")
    if m and first_dev is not None:
        raise AssertionError(f"{field}: player bind after the first Dev bind would reorder F1")

assert order == ["MouseAimCat", "FlightCat", "CameraCat", "HudCat", "DiagCat"], order
assert ui == 52 and first_dev is not None, (ui, first_dev)
print(f"test-f1-menu: OK ({ui} player binds in {len(order)} categories, "
      f"{len(stmts) - ui - 1} internals, reset last)")
