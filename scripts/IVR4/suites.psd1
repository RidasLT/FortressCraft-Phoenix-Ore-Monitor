# Every suite a release has to pass, as test:part. Used by check.ps1 and release.ps1. The log is logs/IVR4/<test>-<part>-<package>.log
@{
 a='core:','native:','scene:start','scene:crowd','scene:walk','scene:trip','scene:vast','scene:giants','scene:lamps','range:','field:','led:off','led:paths','led:side+away'
 b='scene:lampsclassic','view:std+classic','view:own','view:zoom+ownzoom','fade:','same:','mount:'
 c='audio:scene','audio:loop','audio:curve','audio:signals','audio:crowd','audio:rivals','far:','glow:colours','glow:compare','leak:'
 perf='perf:','perf:scene','perf:leds','perf:sound'
 # memory: needs the development player, which opens a network port and so asks for a firewall exception. Not run in IV.R4.
 post='identity:','pingpong:','pixels:'
}
