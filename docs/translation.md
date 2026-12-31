# Translations

The game speaks English and Dutch (Nederlands). The language is picked on the title screen or in the menu's
settings (*Language* / *Taal*), saved in `user://settings.cfg`, and `--lang=nl` / `--lang=en` overrides it. A headless game
(a dedicated host, an AI agent's body) speaks English unless given `--lang`, so what agents and MCP tools read stays
the same.

## How text is translated

- Text is written in English in the code; the English text is the key. Pass it through `Loc` where it is shown:
  - `Loc.T("Save game")`: a fixed text.
  - `Loc.F("Caught a {0} of {1} cm", name, cm)`: a template. Never `Loc.T($"...")`: an interpolated string is no key.
    Numbers in a template are written the language's way (`{0:0.0}` gives `2,5` in Dutch).
  - `Loc.N("Pike")`: marks a text that is translated later, where it is shown through a variable (a table of names, a
    kind's `Name` that a screen passes to `Loc.T(kind.Name)`). It gives the text back as it is.
- Translate where text is shown, not where it is stored: ids, save files, network messages, MCP tool answers and what
  an AI agent reads stay English. A text the server sends is translated by the game that shows it.
- The engine-free code (`Model/`, `Net/Shared/`, the tests) may use `Loc` too: `Scripts/Core/Lang/` is compiled by the
  tests and the server.
- The tables: `Scripts/Core/Lang/nl.<Part>.cs`, each a field of `Loc` named `Nl<Part>` holding `("English", "Dutch")`
  pairs. A new file needs no line anywhere else (they are gathered by reflection).
- `tools/lang_check.py` lists every text shown through `Loc` that has no Dutch entry, entries whose placeholders differ
  from the English, and keys translated twice (`--unused` lists entries nothing uses). Run it after adding text.
- What is not translated: names (people, dogs, horses, towns, peaks, the game's title), key names on the keyboard
  (E, Shift, Ctrl, Esc, Tab, F1), debug output, logs, MCP and agent text.

## Dutch style

Informal and warm: *je* / *jij*, never *u*. Short sentences, the cozy tone of the English. Netherlands Dutch spelling.

| English | Dutch |
| --- | --- |
| journal | dagboek |
| bag | tas |
| Crystal of the Sea | Kristal van de Zee |
| coin(s) | munt(en) |
| trader / the grocer / the jeweller | handelaar / de groenteboer / de juwelier |
| the innkeeper / the ship's merchant / the apothecary | de herbergier / de scheepskoopman / de apotheker |
| notice board / wanted today / triple | prikbord / vandaag gezocht / driedubbel |
| pearl / mother-of-pearl / oyster | parel / parelmoer / oester |
| black pearl / great clam | zwarte parel / doopvontschelp |
| chanterelles / cockles / winterberries | cantharellen / kokkels / winterbessen |
| glow crystal | gloeikristal |
| mermaid | zeemeermin |
| Nerissa's shack | het hutje van Nerissa |
| the wreck of the Marigold / the Grey Heron | het wrak van de Goudsbloem / de Blauwe Reiger |
| the drowned lighthouse / the crystal grotto | de verdronken vuurtoren / de kristalgrot |
| deed(s) (the journal's achievements) | wapenfeit(en) |
| plot (a player's lot) / mark out | perceel / afbakenen |
| lot (a house's place) | kavel |
| build mode | bouwmodus |
| villager / resident | dorpeling / bewoner |
| pet(s) | huisdier(en) |
| tame / wild | tam / wild |
| treat, biscuit | koekje |
| stay / come | blijf / kom |
| whistle | fluiten |
| horse / ride / get off | paard / rijden / afstappen |
| train / stop / platform / locomotive / cab | trein / halte / perron / locomotief / cabine |
| drive (a train, a cable car) / throttle | besturen / gashendel |
| cable car / cabin / valley station / summit station | kabelbaan / gondel / dalstation / bergstation |
| campfire / log | kampvuur / boomstam |
| build together / first stone / pot / give up | samen bouwen / eerste steen / pot / opgeven |
| clock tower / hot springs / fireworks night / town wall | klokkentoren / warmwaterbron / vuurwerkavond / stadsmuur |
| cooking / pan / dish / helping / herb | koken / pan / gerecht / portie / kruid |
| fishing / cast / float / bite / line / rod | vissen / uitwerpen / dobber / beet / lijn / hengel |
| cave / chasm / pillar / den / grotto | grot / kloof / pilaar / hol / grot (achter de kloof) |
| polar bear / mountain goat | ijsbeer / berggeit |
| peak / summit / cairn | bergtop / top / steenmannetje |
| climb / ledge / breath | klimmen / richel / adem |
| the storm (world's end) / faint / come to | de storm / flauwvallen / bijkomen |
| pen / fence / gate | kraal / omheining / hek |
| seat / bench / stool | zitplaats / bank / kruk |
| the Frostlands / northern lights / snow | de Vorstlanden / noorderlicht / sneeuw |
| map / world map | kaart / wereldkaart |
| save / load / quit | opslaan / laden / afsluiten |
| host / guest / join / network | host / gast / meedoen / netwerk |
| interact | gebruiken |
| sprint / walk / jump / swim | rennen / wandelen / springen / zwemmen |
| Space / Mouse wheel / Right-drag / Left-click | Spatie / Muiswiel / Rechts slepen / Linksklik |
