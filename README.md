# Re: Locks

<!-- DESCRIPTION:START -->
REincarnation of the iconic Locks mod!

## Description

This addon adds a new locking door system.

- Doors can be unlocked to allow enemies and prisoners to pass by (only races that have intelligence "humanlike" or above).
  > **Note:** In order to unlock/lock a door, a colonist must "flick" the door. An unflicked door will work as unchanged for enemies and prisoners.
- Doors can exclude visitors (wanna lock some traders?).
- Pet doors for small animals can now be added to doors.
- Pawns that slip through a door held open for someone else (pets, visitors, colonists...) can walk back out, and anyone stuck in a room they can't leave by any door is let out (slaves, penned animals and prisoners in their own cell stay in; a prisoner shut in another prisoner's cell is let out). On by default, switchable per door ("Let trapped pawns out"). Hostiles have their own per-door setting ("Let trapped hostiles out"), off by default so they stay locked in.
- Doors open to colonists and slaves in an emergency: a fire behind the door, or someone downed outside a bed who needs to be rescued. On by default, switchable per door ("Open in emergencies").
- Drafted pawns of the colony (colonists, slaves, mechs) ignore the lock. On by default, switchable per door ("Drafted pawns ignore the lock").
- Workers get through to do ordered work in a room behind the door: repairs, broken-down machines, construction and designations such as deconstruct, mine or cut. Only pawns assigned to that kind of work get in. On by default, switchable per door ("Open for ordered work").
- Doors can be made less preferable for passing by ("Path preference": Normal, Avoid, Strongly avoid, Last resort). Pawns walk around an avoided door when the other way is not much longer (about 10 cells for Avoid, 40 for Strongly avoid), and use a "Last resort" door only when there is no other way or it is a very long detour. The door still opens as usual, and hostile pawns ignore the setting. It takes effect at once, no colonist has to visit the door; set it from the selector next to the title of the **Lock** tab or in the door's settings.
- Prisoners eat behind open doors. Vanilla prisoners only eat food (and use chairs and nutrient paste dispensers) in the room they stand in, so cells opening onto a shared prison hall never sent them out for food, whatever their doors allowed. Now a prisoner also eats in the room behind a door of its own room that is open for it (one room, not a chain). On by default, switchable in the mod settings.
- Doors can be assigned to colonists (you can simply restrict rooms to specific colonists without an allowed area manager).
- New flicking job: locking/unlocking doors. It has a higher priority than the normal flicking job ("Flicking" doors is needed).

## How to use

1. Select a door and left click the **Lock** command if you want to unlock/lock the door.
2. Right click it for more options.
3. Alternatively, you can use the **Lock** inspector tab. It opens by itself when you select a door (can be turned off in the mod settings).

## Performance

This mod has almost zero impact on performance. It's quick and light.

## Why do I need this?

I've created this mod to allow prisoners to walk through doors while keeping the temperature indoors with the Prison Labor mod.

You can use this mod to:

- create heat/cold killboxes,
- steer pawns around the freezer, the prison or a hospital when there's another way, without locking anyone out,
- lock traders inside,
- keep your base safe from animals while preventing pirates from destroying doors,
- lock bedrooms for specific colonists — when that colonist is in a second camp-like base, nobody will sleep in his bed,
- lock areas from dirty visitors, or lock them when a horde of manhunter animals is waiting outside.

## Compatibility

- You can enable this mod on old saves.
- You can disable this mod from saves, but you need to clear all locking/unlocking jobs first (all semi-transparent locks shouldn't be visible).
- There can be compatibility issues with mods that add custom doors with custom security mechanics.
- **Lockable Doors** — as long as you **do not** assign any pawns through the lockable door menu ("set unlockable"), doors will follow this mod's mechanics.
- **Clutter Structure** — this mod leaves management to Clutter Structure, except you can now "unlock" doors with Locks.
- **Giddy-up 2** — a ridden animal can pass any door its rider can. Mounted colonists can lead animals into pens without the gate counting as left open and the animal being let go outside.

## Translations

Locks is fully translated into:

- English
- Chinese, Simplified (简体中文)
- Chinese, Traditional (繁體中文)
- French (Français)
- German (Deutsch)
- Italian (Italiano)
- Japanese (日本語)
- Russian (Русский)
- Spanish, Spain (Español (Castellano))
- Spanish, Latin America (Español (Latinoamérica))

The mod follows the game's language setting. With any other language, it shows English.

Spotted a mistake or want to add a language? Each translated line in `Languages/<Language>/Keyed/Keys.xml` has the English text it was translated from right above it. Corrections and new languages are welcome as issues or pull requests on [GitHub](https://github.com/SlavRim/ReLocks).

## Credits

Original authors: Avius, Hazzer

Original translations: Erazil (French), Dango (Chinese), StoneNimRod (Italian)

- [Original mod](https://steamcommunity.com/sharedfiles/filedetails/?id=1157085076)
- [Source code](https://github.com/SlavRim/ReLocks)
<!-- DESCRIPTION:END -->
<!-- Preview.png (One line, grey "Re:" and "Locks" filled with a top-to-bottom gradient of the palette Blue getting 21% darker like the "Re:" fill does, outlined with a left-to-right gradient from the dark grey of the "Re:" outline to light grey over the middle 50% of the word, plus a small flat house key picture (docs/preview/Key.svg, already drawn diagonal, 47 degrees counter-clockwise from upright, head at the upper left) centred in the counter of the O with a margin to its outline: thin dark grey outline continuing the O outline gradient, fill the light grey gradient of the "Re:" fill reversed (darker at the top, lighter at the bottom), default size): python3 ~/.claude/mod-preview/make-preview.py Assets/About/Preview.png "Re: [c=80,104,148>63,82,116][ol=73,73,73>220,220,220@h50%]Locks[/ol][/c]" --single --image "docs/preview/Key.png;x=640;y=337;h=50" -->
