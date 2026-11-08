## Kaidan GUI Kit — horror effects (yosa lab)
## Ready-to-use images, transforms and transitions for scary scenes. Delete this file if you don't need them.
##
##   show kaidan_vignette                    # dark red edges around the screen
##   show kaidan_blood_edge                  # blood dripping from the top of the screen
##   show kaidan_ofuda at kaidan_flicker, right   # a paper talisman that flickers
##   show kaidan_hitodama at kaidan_float, left   # a floating will-o'-wisp
##   show layer master at kaidan_shake       # shake the whole scene (then: show layer master)
##   show layer master at kaidan_heartbeat   # slow pulsing, like a heartbeat
##   scene black with kaidan_redflash        # a flash of red
##   play sound kaidan_sfx_stinger           # sound effects: see the list at the bottom

image kaidan_vignette = "gui/kaidan/vignette.png"
image kaidan_blood_edge = "gui/kaidan/blood_edge.png"
image kaidan_ofuda = "gui/kaidan/ofuda.png"
image kaidan_ofuda_kai = "gui/kaidan/ofuda_kai.png"
image kaidan_chochin = "gui/kaidan/chochin.png"
image kaidan_hitodama = "gui/kaidan/hitodama.png"

## Shake left and right a few times, then stop
transform kaidan_shake:
    xoffset 0
    block:
        linear 0.04 xoffset 14
        linear 0.04 xoffset -14
        repeat 6
    linear 0.04 xoffset 0

## Flicker like a dying light (loops)
transform kaidan_flicker:
    alpha 1.0
    block:
        pause 1.2
        linear 0.05 alpha 0.35
        linear 0.05 alpha 1.0
        pause 0.3
        linear 0.04 alpha 0.6
        linear 0.06 alpha 1.0
        pause 2.0
        repeat

## Float up and down slowly (loops)
transform kaidan_float:
    yoffset 0
    block:
        ease 1.8 yoffset -22
        ease 1.8 yoffset 0
        repeat

## A heartbeat pulse (loops)
transform kaidan_heartbeat:
    xanchor 0.5 yanchor 0.5 xpos 0.5 ypos 0.5
    zoom 1.0
    block:
        easein 0.08 zoom 1.025
        easeout 0.2 zoom 1.0
        pause 0.08
        easein 0.08 zoom 1.015
        easeout 0.3 zoom 1.0
        pause 0.75
        repeat

## Transitions
define kaidan_redflash = Fade(0.06, 0.0, 0.6, color="#5e0408")
define kaidan_blackout = Fade(0.0, 0.4, 0.9, color="#000")

## Sound effects (game/audio/kaidan)
define kaidan_sfx_bell = "audio/kaidan/sfx_temple_bell.wav"
define kaidan_sfx_creak = "audio/kaidan/sfx_creak.wav"
define kaidan_sfx_wind = "audio/kaidan/sfx_wind.wav"
define kaidan_sfx_heartbeat = "audio/kaidan/sfx_heartbeat.wav"
define kaidan_sfx_stinger = "audio/kaidan/sfx_stinger.wav"
define kaidan_sfx_whisper = "audio/kaidan/sfx_whisper.wav"
define kaidan_sfx_suzu = "audio/kaidan/sfx_suzu.wav"
define kaidan_sfx_knock = "audio/kaidan/sfx_door_knock.wav"
