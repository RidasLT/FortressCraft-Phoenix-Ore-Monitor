"""Offline, byte-level and pixel-level verification of PBR channels and separate GLB card."""
import sys,io,struct,json,hashlib
from pathlib import Path
ROOT=Path(__file__).resolve().parents[1]
sys.path.insert(0,str(ROOT/'tools/python'))
from PIL import Image,ImageChops,ImageOps
a=ROOT/'assets'
def loadpng(k):
    im=Image.open(a/'textures'/f'OM_{k}.png')
    assert im.size==(2048,2048)
    im.load()
    return im
def delta(x,y):
    assert x.size==y.size and x.mode==y.mode,(x.size,y.size,x.mode,y.mode)
    diff=ImageChops.difference(x,y)
    return max(ch.getextrema()[1] for ch in diff.split())
m=loadpng('Metallic');r=loadpng('Roughness')
mask=loadpng('HDRP_Mask')
base=loadpng('BaseColor')
n=loadpng('NormalGL')
red,green,blue,alpha=mask.split()
report={'HDRP':{'R_max_error':delta(red,m),'G_range':green.getextrema(),'B_range':blue.getextrema(),
                'A_max_error':delta(alpha,ImageOps.invert(r))}}
assert report['HDRP']=={'R_max_error':0,'G_range':(255,255),'B_range':(0,0),'A_max_error':0}
for file in [a/'models/OreMonitor.glb',a/'review_only/OreMonitor_Demo.glb']:
    data=file.read_bytes()
    magic,ver,size,js,kind=struct.unpack_from('<4sIII4s',data)
    assert magic==b'glTF' and ver==2 and size==len(data) and kind==b'JSON'
    doc=json.loads(data[20:20+js])
    binary=data[28+js:]
    def lookup(texture):
        source=doc['textures'][texture['index']]['source']
        view=doc['bufferViews'][doc['images'][source]['bufferView']]
        start=view.get('byteOffset',0)
        image=Image.open(io.BytesIO(binary[start:start+view['byteLength']]))
        return image.convert('RGB')
    mat=next(m for m in doc['materials'] if m['name']=='OM | Armour atlas')
    pbr=mat['pbrMetallicRoughness']
    combo=lookup(pbr['metallicRoughnessTexture'])
    fields={'base':delta(base,lookup(pbr['baseColorTexture'])),'normal':delta(n,lookup(mat['normalTexture'])),
            'roughness_G':delta(r,combo.getchannel('G')),'metallic_B':delta(m,combo.getchannel('B'))}
    if '_Demo' in file.name:
        screen=next(m for m in doc['materials'] if 'Display' in m['name'])
        fields['demo']=delta(Image.open(a/'review_only/Panel_Green.png'),lookup(screen['emissiveTexture']))
    report[file.name]={'max_byte_error':fields}
    print(file.name,fields)
    assert max(fields.values())<=1
original=hashlib.sha256((a/'reference/OreMonitor_Reference.png').read_bytes()).hexdigest()
assert original=='8215e087028fd5eb1dcb5db67b4ca192b271dd17e6dbc666128ce843b889e701'
report['reference_sha256']=original
report['status']='PASS'
(ROOT/'docs/channel_checks.json').write_text(json.dumps(report,indent=2),encoding='utf8')
print('PBR channels and reference PASS')
