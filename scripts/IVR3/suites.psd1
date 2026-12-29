# Every suite a release has to pass, as test:part. Used by check.ps1 and release.ps1. The log is logs/IVR3/<test>-<part>-<package>.log
@{
 a='core:','native:','scene:start','scene:crowd','scene:walk','scene:trip','scene:vast','scene:giants','scene:lamps','range:','field:'
 b='scene:lampsclassic','view:std+classic','view:own','view:zoom+ownzoom','fade:','same:','mount:'
 c='audio:scene','audio:loop','audio:curve','audio:signals','audio:crowd','audio:rivals','far:','glow:colours','glow:compare','leak:'
 perf='perf:','perf:scene','perf:leds','perf:sound','memory:'
 post='identity:','pixels:'
}
