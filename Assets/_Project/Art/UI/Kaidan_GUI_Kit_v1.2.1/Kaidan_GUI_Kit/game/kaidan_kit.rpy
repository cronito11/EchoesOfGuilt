## Kaidan — Japanese Ghost Story GUI Kit for Ren'Py — styles and UI sounds  (yosa lab)
## Put this file in your game/ folder. It only adds to the default styles; delete it to go back.

## The name box is blood red, so names are drawn in pale paper color
style say_label:
    color "#f3ecdc"

## UI sounds (wav files in game/audio/kaidan). Sounds play when a button is clicked; hovering only changes the color.
## Set any of these to None to turn a sound off.
define kaidan_click_sound = "audio/kaidan/ui_click.wav"
define kaidan_choice_sound = "audio/kaidan/ui_choice.wav"
define kaidan_toggle_sound = "audio/kaidan/ui_toggle.wav"
define kaidan_slot_sound = "audio/kaidan/ui_save.wav"

style button:
    activate_sound kaidan_click_sound

style choice_button:
    activate_sound kaidan_choice_sound

style check_button:
    activate_sound kaidan_toggle_sound

style radio_button:
    activate_sound kaidan_toggle_sound

style slot_button:
    activate_sound kaidan_slot_sound

## Sounds when the game menu opens and closes
define config.enter_sound = "audio/kaidan/ui_menu_open.wav"
define config.exit_sound = "audio/kaidan/ui_menu_close.wav"
