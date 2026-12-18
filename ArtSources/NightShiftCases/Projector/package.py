from pathlib import Path
from PIL import Image
import shutil,uuid
A=Path(__file__).resolve().parent;S=A.parent/'ship/Assets';D=S/'Resources/TwinQuestArt'
shutil.copyfile(A/'coatings.jpg',D/'Coating.bytes')
p=Image.open(A/'metal_smooth.png').convert('RGBA');p=p.resize((800,800),Image.Resampling.BOX);p.save(D/'Satin.bytes','PNG',optimize=True)
p=Image.open(A/'grain.png').convert('RGB').resize((480,480),Image.Resampling.BOX);p.save(D/'Grain.bytes','PNG',optimize=True)
base=next((S.parent.parent.parent.parent).glob('tw16/build/candidate-rc3/Assets'),None)
def write(f,kind):
 guid=uuid.uuid5(uuid.NAMESPACE_URL,'urn:original:TwinWings:v17:CSGK35:'+f.name).hex
 if kind=='folder':body='folderAsset: yes\nDefaultImporter:\n  externalObjects: {}\n  userData: \n  assetBundleName: \n  assetBundleVariant: \n'
 elif kind=='code':body='MonoImporter:\n  externalObjects: {}\n  serializedVersion: 2\n  defaultReferences: []\n  executionOrder: 0\n  icon: {instanceID: 0}\n  userData: \n  assetBundleName: \n  assetBundleVariant: \n'
 else:body='TextScriptImporter:\n  externalObjects: {}\n  userData: \n  assetBundleName: \n  assetBundleVariant: \n'
 Path(str(f)+'.meta').write_text('fileFormatVersion: 2\nguid: '+guid+'\n'+body)
write(D,'folder')
for f in D.glob('*.bytes'):write(f,'asset')
for f in (S/'Scripts').glob('*.cs'):write(f,'code')
