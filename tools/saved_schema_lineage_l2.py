"""Exact proof of the three previously shipped append-only save blocks. No permission for future schema edits.

Interiors and Wilds shipped in 89644e85; CrystalWar was appended by the CW1 owner decision A (2026-11-28)."""
import hashlib
import subprocess

BASE='a6c86a574cd82e3fee0f4b2f48f922a81127ea24'
REVIEWED='f6f79f32f9f99b38ca2ebbbfff580d5d9c9e31fa'
ANCHOR='f6f79f32f9f99b38ca2ebbbfff580d5d9c9e31fa'
PATH='Assets/NeonSyndicate/Scripts/Runtime/Gameplay/SaveSystem.cs'
DIGEST='33411e05445c53dfdf1073b5e7e2a2f8fe635fe135952828c228f7669c3e87c8'
APPENDS=(b'        // Generated city interiors (CityInteriors): visited doors and the all-visited reward. Old saves start with nothing visited.\n        public InteriorSave Interiors = new InteriorSave();\n',b'        // The wilds (WildsSystem): named places found and the all-found bonus. Old saves start with nothing found.\n        public WildsSave Wilds = new WildsSave();\n',b'        // The Crystal War (CrystalWarSystem): keeps, Strains, sockets, tribute and the War Clock. Old saves start a fresh war.\n        public CrystalWarSave CrystalWar = new CrystalWarSave();\n')
def prefix(data):return data.split(b'public static class SaveSystem')[0]
def exact_append_only(original,reviewed,current):
    if hashlib.sha256(reviewed).hexdigest()!=DIGEST or current!=reviewed:return False
    normalized=reviewed
    for block in APPENDS:
        if normalized.count(block)!=1:return False
        normalized=normalized.replace(block,b'',1)
    return normalized==original and all(reviewed.index(APPENDS[i])<reviewed.index(APPENDS[i+1]) for i in range(len(APPENDS)-1))
def verify(root):
    def old(commit):return prefix(subprocess.check_output(['git','show',commit+':'+PATH],cwd=root))
    if subprocess.run(['git','merge-base','--is-ancestor',REVIEWED,ANCHOR],cwd=root,capture_output=True).returncode:return False
    return exact_append_only(old(BASE),old(REVIEWED),prefix((root/PATH).read_bytes()))
