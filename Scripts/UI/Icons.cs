// The game's icons: one set, drawn in code (SVG paths on a 24 x 24 sheet, a round pen two units wide), so they are sharp at
// any size and take any colour. Icons.Get gives a texture, UiTheme.Icon a control of it. In a drawing, ~ stands for the soft
// fill of the closed shapes and % for a full one (dots). A new icon is one line in All; --ui-gallery shows them all.
using System;
using System.Collections.Generic;
using Godot;

namespace Hearthwick.UI
{
    public static class Icons
    {
        /// <summary>The icon of a phase of the moon (Moonlight/Model/Moon.cs).</summary>
        public static string Moon(int phase) => "moon" + phase;

        static string Phase(int p)
        {
            const string ring = "<circle cx='12' cy='12' r='8'/>";
            if (p == 0) return "<circle cx='12' cy='12' r='8' %/>";
            if (p == 4) return ring + "<circle cx='9.5' cy='10' r='1.7' ~/><circle cx='14.5' cy='13.5' r='2.2' ~/><circle cx='13.7' cy='8' r='.6' %/>";
            // from the top down the dark side's rim, and back up along the edge of the light
            bool wax = p < 4, most = p is 1 or 7;
            string rx = p is 2 or 6 ? "0.01" : most ? "2.6" : "4.8";     // (fatter than they are: they are drawn small)
            return ring + $"<path d='M12 4A8 8 0 0 {(wax ? 0 : 1)} 12 20A{rx} 8 0 0 {(wax == most ? 0 : 1)} 12 4z' %/>";
        }

        static readonly Dictionary<string, string> All = new()
        {
            // the pages and what one can do
            ["map"] = "<path d='M3.5 6.5 9 4l6 2.500L20.5 4v13.500L15 20l-6-2.500L3.5 20z' ~/><path d='M9 4v13.500M15 6.500V20'/>",
            ["journal"] = "<path d='M12 6.500C10 4.8 7 4.5 3.5 4.700v13C7 17.5 10 17.8 12 19.500c2-1.7 5-2 8.5-1.800v-13C17 4.5 14 4.8 12 6.500z' ~/><path d='M12 6.500v13'/>",
            ["bag"] = "<path d='M5 10.500A2.5 2.5 0 0 1 7.5 8h9a2.5 2.5 0 0 1 2.5 2.500V17a3 3 0 0 1-3 3H8a3 3 0 0 1-3-3z' ~/><path d='M9 8V6.500a3 3 0 0 1 6 0V8M5 13h14M12 12v3'/>",
            ["paw"] = "<path d='M12 12c-2.5 0-5 2.6-5 5 0 1.6 1.2 2.5 2.6 2.5.9 0 1.5-.4 2.4-.4s1.5.4 2.4.4c1.4 0 2.6-.9 2.6-2.5 0-2.4-2.5-5-5-5z' ~/><ellipse cx='5.5' cy='11' rx='1.5' ry='2' ~/><ellipse cx='9.3' cy='6.5' rx='1.6' ry='2.2' ~/><ellipse cx='14.7' cy='6.5' rx='1.6' ry='2.2' ~/><ellipse cx='18.5' cy='11' rx='1.5' ry='2' ~/>",
            ["menu"] = "<path d='M5 7h14M5 12h14M5 17h14'/>",
            ["hammer"] = "<path d='M12.5 8.5 4 17l3 3 8.5-8.5' ~/><path d='M10.5 6.5 14 3.500l6.5 6.5-3 3.5-2-2-3-3z' ~/>",
            // (what the towns build together: Projects/)
            ["scaffold"] = "<path d='M9 20.500V9l3-4.500L15 9v11.500z' ~/><path d='M5 20.500V7M19 20.500V7M3.500 11h4M3.500 16h4M16.500 11h4M16.500 16h4M3 20.500h18'/>",
            ["coins"] = "<ellipse cx='10' cy='7' rx='6' ry='2.800' ~/><path d='M4 7v5c0 1.500 2.700 2.800 6 2.800s6-1.300 6-2.800V7M4 12v5c0 1.500 2.700 2.800 6 2.800s6-1.300 6-2.800v-5'/><path d='M19 5.500v3M17.500 7h3'/>",
            ["eye"] = "<path d='M3 12c2.500-4 5.500-6 9-6s6.500 2 9 6c-2.500 4-5.500 6-9 6s-6.500-2-9-6z' ~/><circle cx='12' cy='12' r='2.500'/>",
            ["wall"] = "<path d='M3 20.500V8.500h2.500v2h2.500v-2h2.500v2h3v-2H16v2h2.500v-2H21v12z' ~/><path d='M9 20.500v-3.500a3 3 0 0 1 6 0v3.500M3 14h5M16 14h5'/>",
            ["clock"] = "<circle cx='12' cy='12' r='8.5' ~/><path d='M12 7v5l3.500 2.500'/><circle cx='12' cy='5.300' r='.5' %/><circle cx='12' cy='18.700' r='.5' %/><circle cx='5.300' cy='12' r='.5' %/><circle cx='18.700' cy='12' r='.5' %/>",
            ["steam"] = "<path d='M3.500 14.500h17c0 3.500-3.500 5.500-8.500 5.500s-8.500-2-8.500-5.500z' ~/><path d='M8 11.500c-1.500-1.500 1.500-3 0-5M12 10.500c-1.500-1.800 1.500-3.800 0-6.500M16 11.500c-1.500-1.500 1.500-3 0-5'/>",
            ["rocket"] = "<path d='M12 3.500l3 4V15H9V7.500z' ~/><path d='M9 10H15M12 15v5.500M8.500 17.500l-1 2M15.500 17.500l1 2'/><circle cx='5' cy='6' r='.8' %/><circle cx='19' cy='5' r='.8' %/><circle cx='18.500' cy='11' r='.8' %/>",
            ["plot"] = "<path d='M3.5 20.500l3-6.500h14l-3 6.500z' ~/><path d='M12 17.500V3.500M12 4h7l-2 2.5 2 2.500h-7'/>",
            ["horse"] = "<path d='M7 20.500c0-4 2.5-5 2.5-8-1.5 1-3 1.3-4.5.8L4 11l5-5.500L10 3l2.2 2c4 .5 6.3 3.5 6.3 8 0 3-1 5-1 7.500z' ~/><path d='M13.5 9c1.8 1 2.5 2.8 2.5 5'/><circle cx='10.3' cy='8.6' r='.6' %/>",
            ["fire"] = "<path d='M12.5 3c.6 3.2 5 5 5 9.800a5.5 5.5 0 0 1-11 0c0-2 1-3.5 2-4.3.3 1.4 1 2.2 1.8 2.5 0-3 .7-6.3 2.2-8z' ~/><path d='M4.5 21l15-1.500M4.5 19.500l15 1.5'/>",
            ["snowman"] = "<circle cx='12' cy='15.5' r='5' ~/><circle cx='12' cy='7.5' r='3.2' ~/><path d='M8.5 4.500h7M5 11l2.5 2M19 11l-2.5 2'/><circle cx='12' cy='14' r='.6' %/><circle cx='12' cy='17' r='.6' %/>",
            ["wave"] = "<path d='M8 13V7a1.4 1.4 0 0 1 2.8 0v4V5.500a1.4 1.4 0 0 1 2.8 0V11 7a1.4 1.4 0 0 1 2.8 0v7c0 4-2.2 6.5-5.5 6.5-2.8 0-4-1.5-5.2-3.700l-1.9-3.300a1.4 1.4 0 0 1 2.4-1.400z' ~/><path d='M18.5 3.500c1 .7 1.7 1.7 2 3'/>",
            ["guitar"] = "<path d='M9 18V6l10-2v12'/><circle cx='6.5' cy='18' r='2.5' ~/><circle cx='16.5' cy='16' r='2.5' ~/>",
            ["mermaid"] = "<path d='M12 14c-2.3-3-3.3-6-2.5-10.5 1.5 1 3.5 1 5 0C15.3 8 14.3 11 12 14z' ~/><path d='M12 14c-3.5 0-6.3 2-7.5 6.5 3.2.5 6-.5 7.5-3 1.5 2.5 4.3 3.5 7.5 3C18.3 16 15.5 14 12 14z' ~/>",
            ["look"] = "<path d='M8 4 3.5 7l2 4 2-1v10h9V10l2 1 2-4L16 4c-1 1.8-2.5 2.5-4 2.500S9 5.8 8 4z' ~/>",
            ["chat"] = "<path d='M4 5h16v11.500h-7.500l-4.5 4v-4H4z' ~/><circle cx='8.5' cy='10.7' r='.6' %/><circle cx='12' cy='10.7' r='.6' %/><circle cx='15.5' cy='10.7' r='.6' %/>",
            ["compass"] = "<circle cx='12' cy='12' r='8.5' ~/><path d='M15.5 8.500l-2 5-5 2 2-5z'/>",
            ["carriage"] = "<path d='M4.500 9.500h11c0 3.600-1.500 5.500-4 5.500H8.500c-2.500 0-4-1.900-4-5.500z' ~/><path d='M4.500 9.500C3.500 6 5.500 3.500 9 3.500c0 2.500-1 4.500-2.500 6M15.500 12.500l6-1.500'/><circle cx='10' cy='16.500' r='4' ~/><path d='M10 12.500v8M6 16.500h8'/>",
            ["wheel"] = "<circle cx='12' cy='12' r='2.2' ~/><circle cx='12' cy='5' r='1.8' ~/><circle cx='18.5' cy='9.8' r='1.8' ~/><circle cx='16' cy='17.7' r='1.8' ~/><circle cx='8' cy='17.7' r='1.8' ~/><circle cx='5.5' cy='9.8' r='1.8' ~/>",
            ["gift"] = "<path d='M4 9h16v4H4zM5.5 13v7.500h13V13' ~/><path d='M12 9v11.500M12 9C9 9 7 8 7.5 5.800S11 4.5 12 9c1-4.5 4-5.5 4.5-3.200S15 9 12 9z'/>",
            ["people"] = "<circle cx='9' cy='8' r='3.2' ~/><path d='M3 19.500a6 6 0 0 1 12 0z' ~/><path d='M16 5.200a3.2 3.2 0 0 1 0 5.700M17.5 14a6 6 0 0 1 3.5 5.5'/>",
            ["robot"] = "<rect x='4.5' y='8.5' width='15' height='11' rx='3' ~/><path d='M12 8.500V5M9.5 16h5'/><circle cx='12' cy='4' r='1' %/><circle cx='9' cy='12.5' r='.8' %/><circle cx='15' cy='12.5' r='.8' %/>",
            // the time of day
            ["sun"] = "<circle cx='12' cy='12' r='4' ~/><path d='M12 2.800v2M12 19.200v2M2.8 12h2M19.2 12h2M5.5 5.500l1.4 1.400M17.1 17.100l1.4 1.400M5.5 18.500l1.4-1.400M17.1 6.900l1.4-1.4'/>",
            ["moon"] = "<path d='M19.5 14.500A8 8 0 0 1 9.5 4.500a8 8 0 1 0 10 10z' ~/><path d='M16.5 5v3M15 6.500h3'/>",
            // (the moon's phases: what is dark of it is inked)
            ["moon0"] = Phase(0), ["moon1"] = Phase(1), ["moon2"] = Phase(2), ["moon3"] = Phase(3), ["moon4"] = Phase(4), ["moon5"] = Phase(5), ["moon6"] = Phase(6), ["moon7"] = Phase(7),
            ["dusk"] = "<path d='M7.5 16a4.5 4.5 0 0 1 9 0z' ~/><path d='M3 16h18M7 19.500h10M12 6.500v2M4.8 9.300l1.4 1.300M19.2 9.300l-1.4 1.3'/>",
            // the weather
            ["cloud"] = "<path d='M7 18.500a4 4 0 0 1-.5-8A5.5 5.5 0 0 1 17 9.200a4.700 4.700 0 0 1 0 9.300z' ~/>",
            ["fog"] = "<path d='M6.5 12.500a3.500 3.500 0 0 1 .3-6.500 5 5 0 0 1 9.300-.2 3.700 3.700 0 0 1 1.700 6.700z' ~/><path d='M4 16h11M18 16h2M7 19.500h13M4 19.500h.5'/>",
            ["rain"] = "<path d='M7 14a3.700 3.700 0 0 1-.3-7.400 5.200 5.200 0 0 1 10-.900A4.200 4.200 0 0 1 17 14z' ~/><path d='M8.500 17l-1 3M12.500 17l-1 3M16.500 17l-1 3'/>",
            ["thunder"] = "<path d='M7 13.500a3.700 3.700 0 0 1-.3-7.400 5.200 5.200 0 0 1 10-.900A4.200 4.200 0 0 1 17 13.500z' ~/><path d='M13 12.500l-3 4.500h3.500l-2 4'/>",
            ["snow"] = "<path d='M7 14a3.700 3.700 0 0 1-.3-7.400 5.200 5.200 0 0 1 10-.900A4.200 4.200 0 0 1 17 14z' ~/><circle cx='8' cy='17.5' r='.9' %/><circle cx='12' cy='20' r='.9' %/><circle cx='16' cy='17.5' r='.9' %/>",
            ["rainbow"] = "<path d='M3 18a9 9 0 0 1 18 0M6.500 18a5.500 5.500 0 0 1 11 0M10 18a2 2 0 0 1 4 0'/>",
            // building
            ["select"] = "<path d='M5.5 3.500l4 15.5 3-6 6.5-2z' ~/><path d='M13 13.500l5 5.5'/>",
            ["house"] = "<path d='M6 10v10h12V10l-6-5.500z' ~/><path d='M3 12.5 12 4l9 8.500M10 20v-5.500h4V20'/>",
            ["room"] = "<rect x='3.5' y='3.5' width='17' height='17' rx='1' ~/><path d='M3.5 13H9M12.5 13h1.500v7.500M14 3.500V8'/>",
            ["tower"] = "<path d='M7 9.500h10V21H7z' ~/><path d='M5.5 9.5 12 3l6.5 6.500zM10.5 21v-4.500h3V21'/>",
            ["chair"] = "<path d='M6 11V8a3.5 3.5 0 0 1 3.5-3.500h5A3.5 3.5 0 0 1 18 8v3'/><path d='M3.5 13a2 2 0 0 1 4 0v2h9v-2a2 2 0 0 1 4 0v5.500h-17z' ~/><path d='M6 18.500v2M18 18.500v2'/>",
            ["table"] = "<path d='M3 8h18v3H3z' ~/><path d='M6 11v9M18 11v9'/>",
            ["bed"] = "<path d='M3 19.500V6M21 19.500v-3H3'/><path d='M10 16.500v-6h7a4 4 0 0 1 4 4v2z' ~/><circle cx='6.5' cy='12.3' r='1.8' ~/>",
            ["lamp"] = "<path d='M7.5 9.500h9l1.5 9H6z' ~/><path d='M9 9.500V8a3 3 0 0 1 6 0v1.500M12 12.500v3M5 21h14M12 5V3'/>",
            // (what a dish does: Cooking/)
            ["boot"] = "<path d='M7 3.500h6.500v8l5 2.600a3 3 0 0 1 1.500 2.600V19H7z' ~/><path d='M7 16h13M7 7h3'/>",
            ["swim"] = "<circle cx='17' cy='8' r='2.2' ~/><path d='M5 13.500l6-5.500-2.500-2.500h5M11 8l3.5 5M3 17c1.500 0 1.500 1.500 3 1.500S7.500 17 9 17s1.500 1.500 3 1.500 1.500-1.500 3-1.500 1.500 1.500 3 1.500 1.500-1.500 3-1.500'/>",
            ["fish"] = "<path d='M3.500 12c2.500-4 6-5.500 9-5.500 2.500 0 4.500 1.500 6 3.500l2.500-2.500v9L18.500 14c-1.500 2-3.500 3.500-6 3.500-3 0-6.500-1.500-9-5.500z' ~/><circle cx='8' cy='11' r='.8' %/>",
            ["bubbles"] = "<circle cx='9' cy='14.500' r='5.500' ~/><circle cx='17.500' cy='7.500' r='3' ~/><circle cx='17.500' cy='17.500' r='1.700' ~/><path d='M6.500 13.500a2.800 2.800 0 0 1 2-2'/>",
            ["peak"] = "<path d='M2.500 19.500 9.500 5l4 7 2.500-3.500 5.500 11z' ~/><path d='M7 10.500l2.500 1.500 2-1'/>",
            ["arm"] = "<path d='M5 4.500l4 .5 1 4-2 1.500c.500 1.500 1.500 2.500 3 3 1-2.500 3.500-3.500 5.500-2.800 2.500.900 3.500 3.300 2.800 5.800-.800 2.700-3.300 4-6.800 4-5.500 0-9-3.500-9-9z' ~/>",
            ["bottle"] = "<path d='M10 5v4c-2.500 1.500-3 3-3 5v4a2.500 2.500 0 0 0 2.500 2.500h5A2.500 2.500 0 0 0 17 18v-4c0-2-.5-3.500-3-5V5z' ~/><path d='M9.500 3h5v2h-5zM7.500 14.500c1.500-1 3 .8 4.500 0s3-.8 4.500 0'/>",
            ["pot"] = "<path d='M5 10.500h14V16a4 4 0 0 1-4 4H9a4 4 0 0 1-4-4z' ~/><path d='M3 10.500h18M9 7.500c0-1.7 1.5-1.7 1.5-3.500M13.5 7.500c0-1.7 1.5-1.7 1.5-3.5'/>",
            ["chest"] = "<path d='M4 19.500V9a3.5 3.5 0 0 1 3.5-3.500h9A3.5 3.5 0 0 1 20 9v10.500z' ~/><path d='M4 11.500h16M12 10v3.5'/>",
            ["plant"] = "<path d='M7 14h10l-1.5 6.500h-7z' ~/><path d='M12 14V8.5'/><path d='M12 11c-3.3 0-5-1.7-5-5 3.3 0 5 1.7 5 5z' ~/><path d='M12 9c0-3.3 1.7-5 5-5 0 3.3-1.7 5-5 5z' ~/>",
            ["tree"] = "<path d='M12 14.500c-4 0-6.5-2.5-6.5-5.800S8.3 3 12 3s6.5 2.4 6.5 5.7-2.5 5.8-6.5 5.800z' ~/><path d='M12 21.500V9M12 13l3-2.500M8.5 21.500h7'/>",
            ["shell"] = "<path d='M12 20.5 3.8 11.500a8.2 8.2 0 0 1 16.4 0z' ~/><path d='M12 20.500V3.500M12 20.5 8 5M12 20.5 16 5'/>",
            ["tools"] = "<path d='M4 20l8-8M14 4.500a4 4 0 0 0 5.5 5.500L21 8.500a5 5 0 0 1-6.5 6.500L20 20M4 4l5 5M4 7.5 7.5 4'/>",
            ["brush"] = "<path d='M20.5 3.500c-5 1.5-9 5-11 9.500l2.5 2.500c4.5-2 7.5-6.5 8.5-12z' ~/><path d='M9 13.500c-2.5 0-3.5 1.8-3.5 3.500S4.5 20 3 20.500c4 .7 8-.5 8.5-4.5' ~/>",
            ["roller"] = "<rect x='4' y='3.5' width='13' height='5.5' rx='1.5' ~/><path d='M17 6.200h3v5.300h-8v3'/><rect x='10.5' y='14.5' width='3' height='6.5' rx='1' ~/>",
            ["bricks"] = "<rect x='3' y='5' width='18' height='14' rx='1' ~/><path d='M3 9.700h18M3 14.300h18M9 5v4.700M15 9.700v4.600M9 14.300V19'/>",
            ["paper"] = "<path d='M4 4h16v16H4z' ~/><path d='M4 15.500h16M8 7.500v4.500M12 7.500v4.500M16 7.500v4.5'/>",
            ["floor"] = "<path d='M2.5 12 12 6l9.5 6-9.5 6z' ~/><path d='M7.2 9l9.5 6M16.8 9l-9.5 6'/>",
            ["roof"] = "<path d='M2.5 15.5 12 5.500l9.5 10z' ~/><path d='M12 9.500v6M8 11.500v4M16 11.500v4M5.5 15.500V20M18.5 15.500V20'/>",
            ["door"] = "<path d='M6.5 21V9a5.5 5.5 0 0 1 11 0v12z' ~/><path d='M3.5 21h17'/><circle cx='14.3' cy='13.5' r='.8' %/>",
            ["window"] = "<path d='M5 19V9.500a7 6 0 0 1 14 0V19z' ~/><path d='M12 3.500V19M5 12h14M3.5 19h17'/>",
            ["ladder"] = "<path d='M8 3v18M16 3v18M8 7h8M8 12h8M8 17h8'/>",
            ["stairs"] = "<path d='M3.5 20.500h17v-17H16V8h-4v4H8v4H3.500z' ~/>",
            ["fence"] = "<path d='M5.5 20.500V7l2-2.5 2 2.500v13.500zM14.5 20.500V7l2-2.5 2 2.500v13.500z' ~/><path d='M2.5 10.500h3M9.5 10.500h5M18.5 10.500h3M2.5 16h3M9.5 16h5M18.5 16h3'/>",
            ["gate"] = "<path d='M4 21V4.500M20 21V4.5'/><path d='M4 8.500h16V18H4z' ~/><path d='M4 18 20 8.5'/>",
            ["erase"] = "<path d='M9 19.5 3.5 14l9.5-9.5 7 7-8 8z' ~/><path d='M8 9.500l7 7M9 19.500h11.5'/>",
            ["lock"] = "<rect x='5' y='10.5' width='14' height='10' rx='2.5' ~/><path d='M8 10.500V8a4 4 0 0 1 8 0v2.500M12 14.500v2.500'/>",
            ["unlock"] = "<rect x='5' y='10.5' width='14' height='10' rx='2.5' ~/><path d='M8 10.500V7a4 4 0 0 1 7.700-1.500M12 14.500v2.500'/>",
            ["sled"] = "<path d='M3 14.500h13.500c2.500 0 4-1.500 4-4' /><path d='M3.500 19h14c2.700 0 4.500-2 4.500-4.500'/><path d='M6.500 14.500V19M14 14.500V19'/><path d='M4 11.500h11v3H4z' ~/>",
            ["wing"] = "<path d='M12 5.500 2.500 13.500c3-.8 5-.6 6.500.7 1-.9 2-1.200 3-1.200s2 .3 3 1.200c1.500-1.300 3.500-1.500 6.500-.7z' ~/><path d='M12 5.500V13M9.500 20 12 13l2.500 7M9 20h6'/>",
            ["target"] = "<circle cx='11' cy='13' r='8' ~/><circle cx='11' cy='13' r='4'/><path d='M11 13 20 4M16.500 4.500V7.500h3M17.500 3l-1 1.500M21 6.500l-1.500 1'/>",
            ["trophy"] = "<path d='M7.5 4.500h9V9a4.5 4.500 0 0 1-9 0z' ~/><path d='M7.5 6H4.500c0 3 1.2 4.800 3.500 5M16.500 6h3c0 3-1.200 4.800-3.500 5M12 13.500V17M8.500 20c0-2 1.500-3 3.500-3s3.500 1 3.500 3z'/>",
            ["trash"] = "<path d='M6.5 7l1 13.500h9l1-13.500z' ~/><path d='M4.5 7h15M9.5 7V4.500h5V7M10.5 11v5.500M13.5 11v5.5'/>",
            ["sparkles"] = "<path d='M10.5 3.500l1.9 5.600L18 11l-5.6 1.9-1.9 5.6-1.9-5.600L3 11l5.6-1.900z' ~/><path d='M18.5 15.500v5M16 18h5M18.5 3.500v3M17 5h3'/>",
            ["dice"] = "<rect x='4' y='4' width='16' height='16' rx='3.5' ~/><circle cx='8.5' cy='8.5' r='.9' %/><circle cx='15.5' cy='8.5' r='.9' %/><circle cx='12' cy='12' r='.9' %/><circle cx='8.5' cy='15.5' r='.9' %/><circle cx='15.5' cy='15.5' r='.9' %/>",
            ["palette"] = "<path d='M12 3.500a8.5 8.5 0 1 0 0 17c1.6 0 2-1 1.6-2.2-.5-1.5.4-2.8 2-2.800h2.200c1.7 0 2.7-1.3 2.7-3.200C20.5 7 16.7 3.5 12 3.500z' ~/><circle cx='8' cy='12.5' r='.9' %/><circle cx='9.5' cy='8' r='.9' %/><circle cx='14.3' cy='7.8' r='.9' %/>",
            ["wallsup"] = "<path d='M4 5.500h16v14H4z' ~/><path d='M4 10.200h16M4 14.800h16M12 5.500v4.700M8 10.200v4.600M16 10.200v4.600M12 14.800v4.7'/>",
            ["wallscut"] = "<path d='M4 15h16v4.500H4z' ~/><path d='M12 15v4.500M4 11.500V10M4 7V5.500h1.500M9 5.500h1.500M13.5 5.500H15M18.5 5.500H20V7M20 10v1.5'/>",
            // the small signs of buttons
            ["undo"] = "<path d='M8.5 5.5 4 10l4.5 4.500M4.5 10h10a5 5 0 0 1 0 10H11'/>",
            ["redo"] = "<path d='M15.5 5.5 20 10l-4.5 4.500M19.5 10h-10a5 5 0 0 0 0 10H13'/>",
            ["rotate"] = "<path d='M19 12a7 7 0 1 1-2.2-5.100L19 9M19.5 4v5h-5'/>",
            ["move"] = "<path d='M12 3v18M3 12h18M9.5 5.5 12 3l2.5 2.500M9.5 18.5 12 21l2.5-2.500M5.5 9.5 3 12l2.5 2.500M18.5 9.5 21 12l-2.5 2.5'/>",
            ["copy"] = "<rect x='8.5' y='8.5' width='12' height='12' rx='2' ~/><path d='M5.5 15.500H5A1.5 1.5 0 0 1 3.5 14V5A1.5 1.5 0 0 1 5 3.500h9A1.5 1.5 0 0 1 15.5 5v.5'/>",
            ["check"] = "<path d='M4.5 12.500l5 5L19.5 7'/>",
            ["close"] = "<path d='M6 6l12 12M18 6 6 18'/>",
            ["plus"] = "<path d='M12 5v14M5 12h14'/>",
            ["up"] = "<path d='M5.5 15 12 8.500l6.5 6.5'/>",
            ["down"] = "<path d='M5.5 9l6.5 6.500L18.5 9'/>",
            ["left"] = "<path d='M15 5.5 8.5 12l6.5 6.5'/>",
            ["right"] = "<path d='M9 5.500l6.5 6.500L9 18.5'/>",
            ["save"] = "<path d='M4.5 4.500h12l3 3v12h-15z' ~/><path d='M8 4.500v5h7v-5M8 19.500v-6h8v6'/>",
            ["exit"] = "<path d='M13.5 4H5v16h8.5'/><path d='M10 12h10.500M17 8.500l3.5 3.5-3.5 3.5'/>",
            ["home"] = "<path d='M6 10v10h12V10l-6-5.500z' ~/><path d='M3 12.5 12 4l9 8.5'/>",
            ["help"] = "<circle cx='12' cy='12' r='8.5' ~/><path d='M9.5 9.700a2.5 2.5 0 1 1 3.6 2.200c-.8.4-1.1.9-1.1 1.7'/><circle cx='12' cy='16.5' r='.7' %/>",
            ["screen"] = "<rect x='3' y='4.5' width='18' height='12' rx='1.5' ~/><path d='M8.5 20.500h7M12 16.500v4'/>",
            ["globe"] = "<circle cx='12' cy='12' r='8.5' ~/><path d='M3.5 12h17M12 3.500c3.5 3 3.5 14 0 17M12 3.500c-3.5 3-3.5 14 0 17'/>",
            ["camera"] = "<path d='M3.5 8h4L9 5.500h6L16.5 8h4v11h-17z' ~/><circle cx='12' cy='13.2' r='3.3'/>",
            ["warning"] = "<path d='M12 4 2.5 20h19z' ~/><path d='M12 10v4.5'/><circle cx='12' cy='17.2' r='.6' %/>",
            ["play"] = "<path d='M7 4.500v15l12.5-7.500z' ~/>",
            ["link"] = "<path d='M10 14a4 4 0 0 0 5.7 0l3-3A4 4 0 0 0 13 5.300l-1 1M14 10a4 4 0 0 0-5.7 0l-3 3a4 4 0 0 0 5.7 5.700l1-1'/>",
            ["size"] = "<path d='M4 9V4h5M20 15v5h-5M4 4l6.5 6.500M20 20l-6.5-6.5'/>",
        };

        public static IEnumerable<string> Ids => All.Keys;
        public static bool Has(string id) => id != null && All.ContainsKey(id);

        static readonly Dictionary<(string, int, string), Texture2D> made = new();

        /// <summary>How many times larger than asked the icons are drawn, so they stay sharp where the interface is drawn larger
        /// (UI/UiScale.cs).</summary>
        const int Finer = 2;

        /// <summary>The icon as a texture for a square of px pixels.</summary>
        public static Texture2D Get(string id, int px, Color color)
        {
            if (!All.TryGetValue(id ?? "", out var drawing)) return null;
            int real = Math.Max(4, px) * Finer;
            string c = "#" + color.ToHtml(false);
            if (made.TryGetValue((id, real, c), out var had)) return had;
            string svg = $"<svg xmlns='http://www.w3.org/2000/svg' width='24' height='24' viewBox='0 0 24 24'><g fill='none' stroke='{c}' stroke-width='2' stroke-linecap='round' stroke-linejoin='round'>"
                + drawing.Replace("~", $"fill='{c}' fill-opacity='0.2'").Replace("%", $"fill='{c}'") + "</g></svg>";
            var img = new Image();
            Texture2D tex = null;
            if (img.LoadSvgFromString(svg, real / 24f) == Error.Ok) tex = ImageTexture.CreateFromImage(img);
            else GD.PrintErr($"[icons] {id} does not draw");
            made[(id, real, c)] = tex;
            return tex;
        }
    }
}
