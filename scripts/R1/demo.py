"""Stage I panel generator with a fixed DEMO label. No game data."""
from pathlib import Path
import sys
root = Path(__file__).resolve().parents[2]
sys.path.insert(0,str(root/'scripts'))
import finishes as art
art.DEMO=root/'unity/OreMonitorAssetProject/Assets/Textures'
art.panel('Green','248,560',68.1,'320','12h 57m','DEMO',(8,242,69),art.ore_icon(128*art.S))
