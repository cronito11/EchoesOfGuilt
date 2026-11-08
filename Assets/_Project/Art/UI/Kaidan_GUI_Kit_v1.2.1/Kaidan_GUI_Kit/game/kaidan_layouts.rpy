## Kaidan - Japanese Horror GUI Kit for Ren'Py — screen layouts and extra screens (yosa lab)
## Put this file in your game/ folder. It replaces the layout of these screens from screens.rpy:
##   save / load (card slots), preferences (grouped cards), history (name stamps)
##   quick menu (a quiet row under the text box)
## and adds new screens: Extras menu, CG gallery, music room, chapter select, endings list,
## achievements, name input.
## Delete this file to go back to Ren'Py's default layouts.
##
## ── Quick setup (copy into your own script, e.g. script.rpy) ──────────────────────────────
##   init 5 python:
##       kaidan_gallery_add("Forest at dusk", ["cg forest"])          # unlocks after "cg forest" is shown
##       kaidan_music_add("Main theme", "audio/theme.ogg")           # unlocks after it has played once
##       kaidan_chapter_add("Chapter 1 - The Bell", "chapter1", "Where it all began.")
##       kaidan_ending_add("ending_snow", "Snow on the Shrine", "You stayed until morning.")
##       kaidan_achievement_add("first_bell", "First Bell", "Hear the temple bell.")
##   label start:
##       $ player_name = kaidan_ask_name(_("What is your name?"), default="Hana")
##       ...
##       $ kaidan_ending_reached("ending_snow")      # when the player reaches that ending
##       $ achievement.grant("first_bell")            # Ren'Py's own achievement system
## Nothing is required: empty lists show a short hint instead of an empty page.
## To hide the Extras button, set:  define kaidan_show_extras = False
init offset = 1

define kaidan_show_extras = True

## Background music: an ambient loop starts at the main menu and keeps playing (Music volume changes it live).
## Use your own music by changing this line, or set it to None for silence.
define config.main_menu_music = "audio/kaidan/bgm_night_wind.wav"

## Volume sliders start in the middle, so players can go up or down. The sliders below move the
## real amplitude (0.5 = half), and Ren'Py's default of 0.85 on its own dB scale is that same 0.5.
## The kit's sounds are mastered 6 dB louder to sound right at this middle position.
define config.default_music_volume = 0.85
define config.default_sfx_volume = 0.85
define config.default_voice_volume = 0.85

## Sound played when you let go of the Sound Effects slider, so the player hears the new volume.
define kaidan_sample_sound = "audio/kaidan/sfx_suzu.wav"

## Most visual novels have no voice acting, so the Voice slider is hidden. Set True if your game has voices.
define kaidan_show_voice = False

init python:
    def kaidan_afm_wait(afm_time, chars=50):
        """Seconds Ren'Py waits after a line of `chars` characters at this Auto-Forward setting."""
        return afm_time * (chars + config.afm_bonus) / config.afm_characters

## ── Lists that your script fills (see Quick setup) ────────────────────────────────────────
init python:
    kaidan_gallery = Gallery()
    kaidan_gallery.locked_button = "gui/kaidan/locked.png"
    kaidan_gallery.transition = dissolve
    kaidan_gallery_items = [ ]
    kaidan_music = MusicRoom(fadeout=1.0)
    kaidan_music_items = [ ]
    kaidan_chapters = [ ]
    kaidan_endings = [ ]
    kaidan_achievements = [ ]

    def kaidan_gallery_add(title, images, thumb=None, condition=None):
        """Add one entry to the CG gallery. images: list of image names shown one after another.
        thumb: an image used for the button (default: the first image). condition: a string such as
        "persistent.ending_a" that unlocks the entry instead of having seen the images."""
        name = "kaidan_cg_%d" % len(kaidan_gallery_items)
        kaidan_gallery.button(name)
        if condition is not None:
            kaidan_gallery.condition(condition)
            for i in images:
                kaidan_gallery.image(i)
        else:
            for i in images:
                kaidan_gallery.unlock_image(i)
        kaidan_gallery_items.append((name, title, thumb or images[0]))

    def kaidan_music_add(title, filename, always_unlocked=False):
        """Add one track to the music room. It unlocks after it has played once in the game."""
        kaidan_music.add(filename, always_unlocked=always_unlocked)
        kaidan_music_items.append((title, filename))

    def kaidan_chapter_add(title, label, note="", always_unlocked=False):
        """Add one chapter. It unlocks after the player has reached the label once (on this computer)."""
        kaidan_chapters.append((title, label, note, always_unlocked))

    def kaidan_ending_add(key, title, note=""):
        """Add one ending to the endings list. Mark it with kaidan_ending_reached(key) when the player gets there."""
        kaidan_endings.append((key, title, note))

    def kaidan_ending_reached(key):
        """Remember (for every save on this computer) that the player has reached this ending."""
        if persistent.kaidan_endings_seen is None:
            persistent.kaidan_endings_seen = set()
        persistent.kaidan_endings_seen.add(key)

    def kaidan_ending_seen(key):
        return bool(persistent.kaidan_endings_seen) and key in persistent.kaidan_endings_seen

    def kaidan_achievement_add(name, title, description="", hidden=False):
        """Register an achievement with Ren'Py (achievement.register) and list it on the achievements page.
        Grant it with achievement.grant(name). hidden=True hides the description until it is earned."""
        achievement.register(name)
        kaidan_achievements.append((name, title, description, hidden))

    def kaidan_cg_unlocked(name):
        return kaidan_gallery.buttons[name].check_unlock()

    def kaidan_chapter_unlocked(label, always_unlocked):
        return always_unlocked or renpy.seen_label(label)

    def kaidan_ask_name(prompt=_("What is your name?"), default="", length=16):
        """Show the name input card and return the text (or default if it is left empty)."""
        name = renpy.call_screen("kaidan_name_input", prompt=prompt, default=default, length=length)
        name = (name or "").strip()
        return name or default

## ── Shared styles ─────────────────────────────────────────────────────────────────────────
style kaidan_card_frame is empty:
    background Frame("gui/frame.png", 40, 40)
    padding (48, 36, 48, 36)

style kaidan_heading is empty
style kaidan_heading_text is gui_label_text:
    size 38
    color "#e0444a"

style kaidan_note_text is gui_text:
    size 26
    color "#9a9088"

style kaidan_body_text is gui_text:
    size 30
    color "#e6dfcf"

style kaidan_seal_button is empty:
    xysize (60, 60)
    background Frame("gui/kaidan/seal_idle.png", 14, 14)
    hover_background Frame("gui/kaidan/seal_hover.png", 14, 14)
    selected_background Frame("gui/kaidan/seal_selected.png", 14, 14)
    selected_hover_background Frame("gui/kaidan/seal_selected.png", 14, 14)
    activate_sound kaidan_click_sound

style kaidan_seal_button_text is empty:
    font gui.interface_text_font
    size 28
    align (0.5, 0.5)
    color "#e6dfcf"
    hover_color "#e0444a"
    selected_color "#f3ecdc"

style kaidan_text_button is button:
    padding (12, 6, 12, 6)

style kaidan_text_button_text is button_text:
    size 32

## ── Save / Load: two columns of cards ───────────────────────────────────────────────────
style kaidan_slot_button is empty:
    xysize (664, 196)
    background "gui/kaidan/slot_idle.png"
    hover_background "gui/kaidan/slot_hover.png"
    activate_sound kaidan_slot_sound

style kaidan_slot_number_text is empty:
    font "fonts/ShipporiMinchoB1-ExtraBold.ttf"
    size 40
    color "#e0444a"

style kaidan_slot_time_text is gui_text:
    size 26
    color "#e6dfcf"

style kaidan_slot_name_text is gui_text:
    size 24
    color "#9a9088"

screen file_slots(title):

    default page_name_value = FilePageNameInputValue(pattern=_("Page {}"), auto=_("Automatic saves"), quick=_("Quick saves"))

    use game_menu(title):

        fixed:
            order_reverse True

            ## Page name (click to rename)
            button:
                style "page_label"
                key_events True
                xalign 0.5
                ypos 0
                action page_name_value.Toggle()
                input:
                    style "page_label_text"
                    value page_name_value

            grid 2 3:
                xalign 0.5
                ypos 78
                xspacing 36
                yspacing 22

                for i in range(6):
                    $ slot = i + 1
                    button:
                        style "kaidan_slot_button"
                        action FileAction(slot)
                        key "save_delete" action FileDelete(slot)

                        ## Thumbnail on the left, mounted on paper
                        fixed:
                            pos (26, 24)
                            xysize (264, 148)
                            add "gui/kaidan/thumb_mount.png"
                            if FileLoadable(slot):
                                add Transform(FileScreenshot(slot), xysize=(256, 140)) pos (4, 4)
                            else:
                                add "gui/kaidan/thumb_empty.png" pos (4, 4)

                        vbox:
                            pos (318, 26)
                            spacing 8
                            xsize 320
                            text ("No. %02d" % slot) style "kaidan_slot_number_text"
                            text FileTime(slot, format=_("{#file_time}%b %d %Y  %H:%M"), empty=_("Empty slot")) style "kaidan_slot_time_text"
                            text FileSaveName(slot) style "kaidan_slot_name_text"

            ## Page seals
            hbox:
                xalign 0.5
                yalign 1.0
                spacing 14

                textbutton _("<") style "kaidan_seal_button" action FilePagePrevious()
                key "save_page_prev" action FilePagePrevious()

                if config.has_autosave:
                    textbutton _("{#auto_page}A") style "kaidan_seal_button" action FilePage("auto")
                if config.has_quicksave:
                    textbutton _("{#quick_page}Q") style "kaidan_seal_button" action FilePage("quick")

                for page in range(1, 10):
                    textbutton "[page]" style "kaidan_seal_button" action FilePage(page)

                textbutton _(">") style "kaidan_seal_button" action FilePageNext()
                key "save_page_next" action FilePageNext()

## ── Preferences: four cards ─────────────────────────────────────────────────────────────
style kaidan_pref_card is kaidan_card_frame:
    xsize 668

style kaidan_pref_slider is slider:
    xsize 520

## Radio / check marks: centred on the text with a gap, filled when selected
style radio_button:
    foreground Transform("gui/button/radio_foreground.png", xpos=6, yalign=0.5)
    selected_foreground Transform("gui/button/radio_selected_foreground.png", xpos=6, yalign=0.5)
    left_padding 46

style check_button:
    foreground Transform("gui/button/check_foreground.png", xpos=6, yalign=0.5)
    selected_foreground Transform("gui/button/check_selected_foreground.png", xpos=6, yalign=0.5)
    left_padding 46

style kaidan_pref_value is kaidan_note_text:
    size 24

style kaidan_scale_text is kaidan_note_text:
    size 20

## Tick labels under a slider (first at the left edge, last at the right edge)
screen kaidan_scale(labels):
    fixed:
        xsize 520
        ysize 26
        for i, t in enumerate(labels):
            text t style "kaidan_scale_text" xpos (i / float(len(labels) - 1)) xanchor (i / float(len(labels) - 1))

style kaidan_pref_row_label is kaidan_body_text:
    min_width 240
    yalign 0.5

style kaidan_pref_slider_row is slider:
    xsize 260

screen preferences():

    tag menu

    use game_menu(_("Preferences"), scroll="viewport"):

        grid 2 2:
            xspacing 36
            yspacing 28

            ## Screen
            frame:
                style "kaidan_pref_card"
                ysize 340
                vbox:
                    spacing 6
                    label _("Screen") style "kaidan_heading"
                    if renpy.variant("pc") or renpy.variant("web"):
                        textbutton _("Window") style "radio_button" action Preference("display", "any window")  # "window" is only selected at exactly 1x size (owner 10/29)
                        textbutton _("Fullscreen") style "radio_button" action Preference("display", "fullscreen")
                    textbutton _("Transitions") style "check_button" action InvertSelected(Preference("transitions", "toggle"))

            ## Skip
            frame:
                style "kaidan_pref_card"
                ysize 340
                vbox:
                    spacing 6
                    label _("Skip") style "kaidan_heading"
                    textbutton _("Unseen Text") style "check_button" action Preference("skip", "toggle")
                    textbutton _("After Choices") style "check_button" action Preference("after choices", "toggle")

            ## Reading: each slider shows what it means right now, with a scale underneath (owner 10/29)
            frame:
                style "kaidan_pref_card"
                ysize 390
                vbox:
                    spacing 2
                    label _("Reading") style "kaidan_heading"
                    hbox:
                        text _("Text Speed") style "kaidan_body_text"
                        null width 20
                        text (_("Instant") if not preferences.text_cps else (_("%d characters / s") % round(preferences.text_cps))) style "kaidan_pref_value" yalign 1.0
                    bar value Preference("text speed") style "kaidan_pref_slider"
                    use kaidan_scale([_("20/s"), _("65/s"), _("110/s"), _("155/s"), _("Instant")])
                    null height 10
                    hbox:
                        text _("Auto-Forward Time") style "kaidan_body_text"
                        null width 20
                        text (_("about %.1f s / line") % kaidan_afm_wait(preferences.afm_time)) style "kaidan_pref_value" yalign 1.0
                    bar value Preference("auto-forward time") style "kaidan_pref_slider"
                    use kaidan_scale(["%.1f s" % kaidan_afm_wait(t) for t in (0.5, 7.875, 15.25, 22.625, 30.0)])
                    text _("Wait after a 50-character line") style "kaidan_scale_text"

            ## Sound: one row per channel (label left, slider right) so three sliders fit the card
            frame:
                style "kaidan_pref_card"
                ysize 390
                vbox:
                    spacing 14
                    label _("Sound") style "kaidan_heading"
                    if config.has_music:
                        hbox:
                            text _("Music") style "kaidan_pref_row_label"
                            bar value DictValue(preferences.volumes, "music", 1.0) style "kaidan_pref_slider_row" yalign 0.5
                    if config.has_sound:
                        hbox:
                            text _("Sound Effects") style "kaidan_pref_row_label"
                            bar value DictValue(preferences.volumes, "sfx", 1.0) style "kaidan_pref_slider_row" yalign 0.5 released Play("sound", kaidan_sample_sound)  # plays a sample at the new volume when you let go
                            if config.sample_sound:
                                textbutton _("Test") style "kaidan_text_button" action Play("sound", config.sample_sound) yalign 0.5
                    if config.has_voice and kaidan_show_voice:
                        hbox:
                            text _("Voice") style "kaidan_pref_row_label"
                            bar value DictValue(preferences.volumes, "voice", 1.0) style "kaidan_pref_slider_row" yalign 0.5
                    if config.has_music or config.has_sound or config.has_voice:
                        textbutton _("Mute All") style "check_button" action Preference("all mute", "toggle")

## ── History: a name stamp and a brush rule between lines ─────────────────────────────────
style kaidan_history_name is empty:
    xsize 250
    background Frame("gui/namebox.png", 12, 6)
    padding (14, 4, 14, 6)

style kaidan_history_name_text is gui_text:
    size 26
    color "#f3ecdc"
    xalign 0.5
    textalign 0.5

style kaidan_history_text is gui_text:
    size 30
    color "#e6dfcf"
    xsize 1040

screen history():

    tag menu
    predict False

    use game_menu(_("History"), scroll="viewport", yinitial=1.0, spacing=0):

        vbox:
            spacing 0
            for h in _history_list:
                hbox:
                    spacing 36
                    if h.who:
                        frame:
                            style "kaidan_history_name"
                            yalign 0.0
                            text h.who style "kaidan_history_name_text" substitute False
                    else:
                        null width 250
                    $ what = renpy.filter_text_tags(h.what, allow=gui.history_allow_tags)
                    text what style "kaidan_history_text" substitute False
                add "gui/kaidan/rule.png" xpos 0 ypos 8
                null height 22

            if not _history_list:
                text _("The dialogue history is empty.") style "kaidan_note_text"

## ── Extras: five cards (3 + 2) ────────────────────────────────────────────────────────
style kaidan_extra_button is empty:
    xysize (430, 372)
    background Frame("gui/frame.png", 40, 40)
    hover_background Frame("gui/kaidan/card_hover.png", 40, 40)
    padding (40, 34, 40, 30)
    activate_sound kaidan_click_sound

style kaidan_extra_title_text is empty:
    font "fonts/ShipporiMinchoB1-ExtraBold.ttf"
    size 42
    color "#e6dfcf"
    hover_color "#e0444a"

## Back button shown on every screen opened from Extras.
style kaidan_back_button is empty:
    xpos 470
    ypos 34
    padding (10, 6)
    activate_sound kaidan_click_sound

style kaidan_back_button_text is empty:
    font "fonts/ShipporiMinchoB1-ExtraBold.ttf"
    size 32
    color "#e0444a"
    hover_color "#e6dfcf"

screen kaidan_back_to_extras():
    textbutton _("< Extras") style "kaidan_back_button" text_style "kaidan_back_button_text" action ShowMenu("kaidan_extras")

screen kaidan_extra_card(title, note, icon, count, total, target):
    button:
        style "kaidan_extra_button"
        action ShowMenu(target)
        vbox:
            xalign 0.5
            spacing 10
            add icon xalign 0.5 zoom 0.75
            text title style "kaidan_extra_title_text" xalign 0.5
            text note style "kaidan_note_text" xalign 0.5
            text ("%d / %d" % (count, total)) style "kaidan_body_text" xalign 0.5

screen kaidan_extras():
    tag menu

    $ cg_open = sum(1 for n, t, th in kaidan_gallery_items if kaidan_cg_unlocked(n))
    $ mu_open = sum(1 for t, f in kaidan_music_items if kaidan_music.is_unlocked(f))
    $ ch_open = sum(1 for t, l, n, a in kaidan_chapters if kaidan_chapter_unlocked(l, a))
    $ en_open = sum(1 for k, t, n in kaidan_endings if kaidan_ending_seen(k))
    $ ac_open = sum(1 for n, t, d, h in kaidan_achievements if achievement.has(n))

    use game_menu(_("Extras")):
        vbox:
            xalign 0.5
            spacing 30
            hbox:
                xalign 0.5
                spacing 30
                use kaidan_extra_card(_("Gallery"), _("Pictures you have seen"), "gui/kaidan/icon_gallery.png", cg_open, len(kaidan_gallery_items), "kaidan_cg_gallery")
                use kaidan_extra_card(_("Music"), _("Songs you have heard"), "gui/kaidan/icon_music.png", mu_open, len(kaidan_music_items), "kaidan_music_room")
                use kaidan_extra_card(_("Chapters"), _("Replay from a chapter"), "gui/kaidan/icon_chapter.png", ch_open, len(kaidan_chapters), "kaidan_chapter_select")
            hbox:
                xalign 0.5
                spacing 30
                use kaidan_extra_card(_("Endings"), _("Endings you have reached"), "gui/kaidan/icon_ending.png", en_open, len(kaidan_endings), "kaidan_endings_list")
                use kaidan_extra_card(_("Achievements"), _("What you have done"), "gui/kaidan/icon_achievement.png", ac_open, len(kaidan_achievements), "kaidan_achievement_list")

## ── CG gallery: 4 × 3 thumbnails per page ───────────────────────────────────────────────
screen kaidan_cg_gallery():
    tag menu
    default page = 0
    $ per = 12
    $ pages = max(1, (len(kaidan_gallery_items) + per - 1) // per)
    $ shown = kaidan_gallery_items[page * per:(page + 1) * per]

    use game_menu(_("Gallery")):
        fixed:
            if not kaidan_gallery_items:
                text _("No pictures yet. Add them with kaidan_gallery_add(...) (see the top of kaidan_layouts.rpy).") style "kaidan_note_text" xalign 0.5 yalign 0.4 xsize 1100 textalign 0.5
            else:
                grid 4 3:
                    xalign 0.5
                    ypos 20
                    xspacing 28
                    yspacing 26
                    for name, title, thumb in shown:
                        vbox:
                            spacing 6
                            fixed:
                                xysize (316, 178)
                                add "gui/kaidan/thumb_mount_large.png"
                                add kaidan_gallery.make_button(name, Transform(thumb, xysize=(300, 162)), locked="gui/kaidan/locked.png", xysize=(300, 162), hover_border="gui/kaidan/thumb_hover.png") pos (8, 8)
                            text (title if kaidan_cg_unlocked(name) else "? ? ?") style "kaidan_note_text" xalign 0.5
                    for i in range(per - len(shown)):
                        null
                if pages > 1:
                    hbox:
                        xalign 0.5
                        yalign 1.0
                        spacing 14
                        for p in range(pages):
                            textbutton str(p + 1) style "kaidan_seal_button" action SetScreenVariable("page", p)

    use kaidan_back_to_extras

## ── Music room ──────────────────────────────────────────────────────────────────────────
style kaidan_track_button is empty:
    xsize 1100
    ysize 64
    padding (24, 8, 24, 8)
    hover_background "gui/kaidan/track_hover.png"
    selected_background "gui/kaidan/track_hover.png"
    activate_sound None

style kaidan_track_button_text is gui_text:
    size 32
    color "#e6dfcf"
    hover_color "#e0444a"
    selected_color "#e0444a"
    insensitive_color "#9a9088"

screen kaidan_music_room():
    tag menu

    $ after = [kaidan_music.Stop()] + ([Play("music", config.main_menu_music)] if (main_menu and config.main_menu_music) else [])
    on "replaced" action after

    use game_menu(_("Music"), scroll="viewport"):
        vbox:
            spacing 6
            if not kaidan_music_items:
                text _("No songs yet. Add them with kaidan_music_add(...) (see the top of kaidan_layouts.rpy).") style "kaidan_note_text" xsize 1100
            for i, (title, f) in enumerate(kaidan_music_items):
                if kaidan_music.is_unlocked(f):
                    textbutton ("%02d   %s" % (i + 1, title.replace("[", "[["))) style "kaidan_track_button" action kaidan_music.Play(f)
                else:
                    textbutton ("%02d   ? ? ?" % (i + 1)) style "kaidan_track_button" action None
                add "gui/kaidan/rule.png"
            if kaidan_music_items:
                null height 24
                hbox:
                    spacing 40
                    textbutton _("Previous") style "kaidan_text_button" action kaidan_music.Previous()
                    textbutton _("Stop") style "kaidan_text_button" action kaidan_music.Stop()
                    textbutton _("Next") style "kaidan_text_button" action kaidan_music.Next()

    use kaidan_back_to_extras

## ── Chapter select ──────────────────────────────────────────────────────────────────────
style kaidan_chapter_button is empty:
    xysize (1300, 120)
    background "gui/kaidan/chapter_idle.png"
    hover_background "gui/kaidan/chapter_hover.png"
    insensitive_background "gui/kaidan/chapter_locked.png"
    padding (120, 12, 40, 12)
    activate_sound kaidan_click_sound

style kaidan_chapter_title_text is empty:
    font "fonts/ShipporiMinchoB1-ExtraBold.ttf"
    size 36
    color "#e6dfcf"
    hover_color "#e0444a"
    insensitive_color "#9a9088"

style kaidan_chapter_number_text is empty:
    font "fonts/ShipporiMinchoB1-ExtraBold.ttf"
    size 36
    color "#e0444a"
    hover_color "#f3ecdc"
    insensitive_color "#9a9088"

screen kaidan_chapter_select():
    tag menu

    use game_menu(_("Chapters"), scroll="viewport"):
        vbox:
            spacing 20
            if not kaidan_chapters:
                text _("No chapters yet. Add them with kaidan_chapter_add(...) (see the top of kaidan_layouts.rpy).") style "kaidan_note_text" xsize 1100
            for i, (title, label, note, always) in enumerate(kaidan_chapters):
                $ ok = kaidan_chapter_unlocked(label, always)
                button:
                    style "kaidan_chapter_button"
                    action (Confirm(_("Start from this chapter?"), Start(label)) if ok else None)
                    fixed:
                        text str(i + 1) style "kaidan_chapter_number_text" xpos -58 xanchor 0.5 ypos 48 yanchor 0.5
                        vbox:
                            spacing 2
                            yalign 0.5
                            text (title if ok else _("Locked")) style "kaidan_chapter_title_text"
                            if ok and note:
                                text note style "kaidan_note_text"

    use kaidan_back_to_extras

## ── Endings list ───────────────────────────────────────────────────────────────────────
style kaidan_row_frame is empty:
    xysize (1300, 120)
    padding (120, 12, 40, 12)

screen kaidan_endings_list():
    tag menu

    use game_menu(_("Endings"), scroll="viewport"):
        vbox:
            spacing 20
            if not kaidan_endings:
                text _("No endings yet. Add them with kaidan_ending_add(...) (see the top of kaidan_layouts.rpy).") style "kaidan_note_text" xsize 1100
            for i, (key, title, note) in enumerate(kaidan_endings):
                $ ok = kaidan_ending_seen(key)
                frame:
                    style "kaidan_row_frame"
                    background ("gui/kaidan/chapter_idle.png" if ok else "gui/kaidan/chapter_locked.png")
                    fixed:
                        text str(i + 1) style "kaidan_chapter_number_text" xpos -58 xanchor 0.5 ypos 48 yanchor 0.5 color ("#e0444a" if ok else "#9a9088")
                        vbox:
                            spacing 2
                            yalign 0.5
                            text (title if ok else "? ? ?") style "kaidan_chapter_title_text" color ("#e6dfcf" if ok else "#9a9088")
                            if ok and note:
                                text note style "kaidan_note_text"

    use kaidan_back_to_extras

## ── Achievements: two columns of plaques ────────────────────────────────────────────────
style kaidan_plaque is empty:
    xysize (664, 150)
    padding (150, 22, 30, 20)

screen kaidan_achievement_list():
    tag menu

    use game_menu(_("Achievements"), scroll="viewport"):
        vbox:
            if not kaidan_achievements:
                text _("No achievements yet. Add them with kaidan_achievement_add(...) (see the top of kaidan_layouts.rpy).") style "kaidan_note_text" xsize 1100
            $ plaque_rows = (len(kaidan_achievements) + 1) // 2 or 1
            grid 2 plaque_rows:
                allow_underfull True
                xspacing 36
                yspacing 22
                for name, title, desc, hidden in kaidan_achievements:
                    $ got = achievement.has(name)
                    frame:
                        style "kaidan_plaque"
                        background ("gui/kaidan/plaque_got.png" if got else "gui/kaidan/plaque_idle.png")
                        vbox:
                            spacing 6
                            text title style "kaidan_chapter_title_text" size 34 color ("#e6dfcf" if got else "#9a9088")
                            text (desc if (got or not hidden) else _("Hidden until you earn it.")) style "kaidan_note_text" xsize 470
                if len(kaidan_achievements) % 2:
                    null
                if not kaidan_achievements:
                    null
                    null

    use kaidan_back_to_extras

## ── Quick menu: a quiet row under the text box ──────────────────────────────────────────
style kaidan_quick_button is empty:
    padding (18, 4, 18, 4)
    activate_sound kaidan_click_sound

style kaidan_quick_button_text is empty:
    font gui.interface_text_font
    size 24
    color "#b8afa3"
    hover_color "#e0444a"
    selected_color "#e0444a"
    outlines [ (2, "#0d0b0f", 0, 0) ]

style kaidan_quick_dot is kaidan_quick_button_text:
    yalign 0.5

screen quick_menu():
    zorder 100
    if quick_menu:
        hbox:
            style_prefix "kaidan_quick"
            xalign 0.5
            yalign 0.995
            textbutton _("Back") action Rollback()
            text "·" style "kaidan_quick_dot"
            textbutton _("History") action ShowMenu("history")
            text "·" style "kaidan_quick_dot"
            textbutton _("Skip") action Skip() alternate Skip(fast=True, confirm=True)
            text "·" style "kaidan_quick_dot"
            textbutton _("Auto") action Preference("auto-forward", "toggle")
            text "·" style "kaidan_quick_dot"
            textbutton _("Save") action ShowMenu("save")
            text "·" style "kaidan_quick_dot"
            textbutton _("Q.Save") action QuickSave()
            text "·" style "kaidan_quick_dot"
            textbutton _("Q.Load") action QuickLoad()
            text "·" style "kaidan_quick_dot"
            textbutton _("Prefs") action ShowMenu("preferences")

## ── Name input card ─────────────────────────────────────────────────────────────────────
screen kaidan_name_input(prompt=_("What is your name?"), default="", length=16):
    modal True
    zorder 200
    default typed = default

    add "gui/overlay/confirm.png"

    frame:
        style "kaidan_card_frame"
        background Frame("gui/confirm_frame.png", 40, 40)
        xysize (980, 420)
        align (0.5, 0.5)

        vbox:
            xalign 0.5
            yalign 0.5
            spacing 28

            text prompt style "kaidan_heading_text" xalign 0.5

            fixed:
                xysize (640, 80)
                xalign 0.5
                add "gui/kaidan/input_line.png" yalign 1.0
                input:
                    value ScreenVariableInputValue("typed", returnable=True)
                    length length
                    size 44
                    color "#e6dfcf"
                    xalign 0.5
                    yalign 0.4

            textbutton _("OK"):
                style "kaidan_seal_button"
                xysize (120, 64)
                xalign 0.5
                action Return(typed)
