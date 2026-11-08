## Kaidan GUI Kit — main menu layout (yosa lab)
## A centered title with a pale brush stroke. At first only "Begin" is shown on the washi band;
## pressing it opens the menu (Start, Load, Preferences ...). Start and Quit ask for confirmation.
## Delete this file to go back to Ren'Py's default main menu layout.
init offset = 1

## True after the player presses "Begin" (reset each time the game returns to the title)
default kaidan_menu_open = False

style kaidan_title is main_menu_title:
    font "fonts/ShipporiMinchoB1-ExtraBold.ttf"
    size 116
    color "#ece4d2"
    outlines [ (6, "#0d0b0f", 0, 0), (14, "#5e040833", 0, 0) ]
    xalign 0.5

style kaidan_version is main_menu_version:
    size 30
    color "#9a9088"
    outlines [ (3, "#0d0b0f", 0, 0) ]
    xalign 0.5

style kaidan_menu_button is navigation_button:
    size_group None
    xsize None
    xminimum 0

style kaidan_menu_button_text is navigation_button_text:
    size 42
    idle_color "#d8d0c0"
    hover_color "#e0444a"

style kaidan_begin_button is kaidan_menu_button

style kaidan_begin_button_text is kaidan_menu_button_text:
    size 50
    kerning 6

screen main_menu():
    tag menu

    add gui.main_menu_background
    add "gui/overlay/main_menu.png"

    if gui.show_name:
        vbox:
            xalign 0.5
            ypos 96
            spacing 6
            text "[config.name!t]" style "kaidan_title"
            add "gui/kaidan_divider.png" xalign 0.5
            text "[config.version]" style "kaidan_version"

    if not kaidan_menu_open:
        textbutton _("Begin"):
            style "kaidan_begin_button"
            xalign 0.5
            yalign 0.955
            action SetVariable("kaidan_menu_open", True)
    else:
        hbox:
            style_prefix "kaidan_menu"
            xalign 0.5
            yalign 0.955
            spacing 64
            at kaidan_menu_appear

            textbutton _("Start") action Confirm(_("Start a new game?"), Start())
            textbutton _("Load") action ShowMenu("load")
            textbutton _("Preferences") action ShowMenu("preferences")
            if getattr(store, "kaidan_show_extras", False) and renpy.has_screen("kaidan_extras"):
                textbutton _("Extras") action ShowMenu("kaidan_extras")
            textbutton _("About") action ShowMenu("about")
            if renpy.variant("pc") or (renpy.variant("web") and not renpy.variant("mobile")):
                textbutton _("Help") action ShowMenu("help")
            if renpy.variant("pc"):
                textbutton _("Quit") action Quit(confirm=True)

transform kaidan_menu_appear:
    alpha 0.0
    linear 0.25 alpha 1.0

## The menu on the left of the game menu (Load, Preferences ...). Same as Ren'Py's default, except that
## Start and Quit always ask for confirmation, even from the title screen.
screen navigation():

    vbox:
        style_prefix "navigation"

        xpos gui.navigation_xpos
        yalign 0.5

        spacing gui.navigation_spacing

        if main_menu:
            textbutton _("Start") action Confirm(_("Start a new game?"), Start())
        else:
            textbutton _("History") action ShowMenu("history")
            textbutton _("Save") action ShowMenu("save")

        textbutton _("Load") action ShowMenu("load")
        textbutton _("Preferences") action ShowMenu("preferences")

        ## Extras (gallery, music, chapters) comes from kaidan_layouts.rpy; hidden if that file is removed
        if getattr(store, "kaidan_show_extras", False) and renpy.has_screen("kaidan_extras"):
            textbutton _("Extras") action ShowMenu("kaidan_extras")

        if _in_replay:
            textbutton _("End Replay") action EndReplay(confirm=True)
        elif not main_menu:
            textbutton _("Main Menu") action MainMenu()

        textbutton _("About") action ShowMenu("about")

        if renpy.variant("pc") or (renpy.variant("web") and not renpy.variant("mobile")):
            textbutton _("Help") action ShowMenu("help")

        if renpy.variant("pc"):
            textbutton _("Quit") action Quit(confirm=True)

## Closing the window (the X button or Alt+F4) also asks first.
define config.quit_action = Quit(confirm=True)

