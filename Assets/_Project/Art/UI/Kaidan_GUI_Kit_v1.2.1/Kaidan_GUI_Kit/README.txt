Kaidan — Japanese Ghost Story GUI Kit for Ren'Py  —  yosa lab
==============================================================

A Japanese horror GUI for Ren'Py: dark paper panels, blood-red ink, paper talismans (ofuda),
will-o'-wisps (hitodama) and shrine lanterns, plus 24 matching sounds and ready-made horror effects.

Version 1.2.1. Tested with Ren'Py 8.5.3, on a new project at 1920x1080.

---------------------------------------------
WHAT'S INSIDE
---------------------------------------------
game/gui/              GUI images (dialogue box, name box, choice buttons, frames, save slots, menus,
                       night shrine background, sliders, scrollbars, check/radio, notify, skip, window icon,
                       phone layouts)
game/gui/kaidan/       Effect images: talisman x2, lantern, will-o'-wisp, red vignette, blood drip edge
game/gui.rpy           Ren'Py's default gui.rpy (8.5.3, 1920x1080) with this kit's colors and fonts
game/kaidan_kit.rpy    Extra styles and the UI sound settings (delete it to remove the sounds)
game/kaidan_screens.rpy  Title screen: centered title, a "Begin" button that opens the menu,
                       and confirmation before Start and Quit (delete it for the default layout)
game/kaidan_layouts.rpy    New in 1.2: card-style Save/Load, Preferences in four cards, History with
                     name stamps, a quiet quick menu, and new screens: Extras, CG Gallery, Music Room,
                     Chapter Select, Endings, Achievements, Name Input (delete it for the default layouts)
game/kaidan_effects.rpy  Horror effects: shake, flicker, float, heartbeat, red flash, blackout,
                       effect images and sound names (delete it if you don't need them)
game/audio/kaidan/     16 UI sounds + 8 horror sounds (.wav)
game/fonts/            Shippori Mincho B1 Medium & ExtraBold (SIL Open Font License, see the OFL file)
preview/               Screenshots

---------------------------------------------
HOW TO INSTALL (new or default-GUI project, 1920x1080)
---------------------------------------------
1. Back up your project's game/gui folder and game/gui.rpy.
2. Copy the contents of this kit's "game" folder into your project's "game" folder.
   Allow it to replace gui.rpy and the images in game/gui.
3. Delete the game/cache folder if it exists, then launch your game.

This kit is made for 1920x1080 projects. It is NOT designed for 1280x720 projects: the screens
will not fit (tested). Please use a 1920x1080 project.

---------------------------------------------
HORROR EFFECTS (game/kaidan_effects.rpy)
---------------------------------------------
    show kaidan_vignette                          # dark red edges around the screen
    show kaidan_blood_edge                        # blood dripping from the top
    show kaidan_ofuda at kaidan_flicker, right    # a flickering paper talisman
    show kaidan_hitodama at kaidan_float, left    # a floating will-o'-wisp
    show layer master at kaidan_shake             # shake the scene
    show layer master at kaidan_heartbeat         # pulse like a heartbeat (stop with: show layer master)
    scene black with kaidan_redflash              # a flash of red
    play sound kaidan_sfx_stinger                 # a scare sound

Horror sounds: kaidan_sfx_bell (temple bell), kaidan_sfx_creak, kaidan_sfx_wind, kaidan_sfx_heartbeat,
kaidan_sfx_stinger, kaidan_sfx_whisper (breath-like noise, no words), kaidan_sfx_suzu (shrine bells),
kaidan_sfx_knock

---------------------------------------------
SCREENS IN THIS KIT
---------------------------------------------
Title (Begin -> menu), Save, Load, Preferences, History, About, Help, Confirm (Start / Quit / overwrite),
Dialogue box, Name box, Choices, Quick menu, Notify, Skip, NVL, and from kaidan_layouts.rpy:
Extras, CG Gallery, Music Room, Chapter Select, Endings, Achievements, Name Input.

---------------------------------------------
EXTRAS: GALLERY, MUSIC, CHAPTERS, ENDINGS, ACHIEVEMENTS, NAME INPUT
---------------------------------------------
Add your own entries anywhere in your script (for example at the top of script.rpy):

    init 5 python:
        kaidan_gallery_add("Forest at dusk", ["cg forest"])        # unlocks after "cg forest" is shown
        kaidan_music_add("Main theme", "audio/theme.ogg")         # unlocks after it has played once
        kaidan_chapter_add("Chapter 1 - The Bell", "chapter1", "Where it all began.")
        kaidan_ending_add("ending_snow", "Snow on the Shrine", "You stayed until morning.")
        kaidan_achievement_add("first_bell", "First Bell", "Hear the temple bell.")

    label start:
        $ player_name = kaidan_ask_name("What is your name?", default="Hana")
        ...
        $ kaidan_ending_reached("ending_snow")      # when the player reaches that ending
        $ achievement.grant("first_bell")            # Ren'Py's own achievement system

- A chapter unlocks once the player has reached its label. An empty list shows a short hint.
- To hide the Extras button:  define kaidan_show_extras = False

---------------------------------------------
CUSTOMIZING
---------------------------------------------
- Colors: game/gui.rpy, at the top (gui.accent_color, gui.text_color ...)
- Fonts: gui.name_text_font / gui.interface_text_font in game/gui.rpy
- UI sounds: game/kaidan_kit.rpy. Set a sound to None to turn it off, or point it to another file.
  Included but not assigned by default: ui_hover (if you want a hover sound), ui_confirm, ui_cancel,
  ui_page, ui_load, ui_notify, ui_error, ui_start, ui_quit, ui_slider

---------------------------------------------
LICENSE (short version — see LICENSE.txt)
---------------------------------------------
- Use in free and commercial games: OK. Modify: OK. No credit required (a credit is appreciated).
- Do not resell or redistribute the images/sounds as an asset pack, even if modified.
- The kanji on the talismans (封 "seal", 怪 "strange") and lanterns (祭 "festival") are decorative;
  they are not copied from any real shrine or temple.

yosa lab  https://yosa-lab.itch.io/
