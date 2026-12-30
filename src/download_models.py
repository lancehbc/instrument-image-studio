"""Fetch only the three upstream weights. Never send product files."""
from pathlib import Path
from urllib.request import urlopen
import hashlib
import shutil

FILES = [
    ('isnet-general-use', 'isnet-general-use.onnx', '60920e99c45464f2ba57bee2ad08c919a52bbf852739e96947fbb4358c0d964a'),
    ('birefnet-general', 'BiRefNet-general-epoch_244.onnx', '58f621f00f5d756097615970a88a791584600dcf7c45b18a0a6267535a1ebd3c'),
    ('birefnet-hrsod', 'BiRefNet-HRSOD_DHU-epoch_115.onnx', '4f5837663194fb88f603b76782eae05a3c29f5749872ca1bfb636bd26e7f6bfc'),
]
BASE = 'https://github.com/danielgatis/rembg/releases/download/v0.0.0/'

def verify(path, expected):
    with path.open('rb') as stream:
        if hashlib.file_digest(stream,'sha256').hexdigest()!=expected:
            raise ValueError('SHA-256 mismatch: '+path.name)

def main(directory):
    directory.mkdir(exist_ok=True)
    for name, remote, expected in FILES:
        dest=directory/(name+'.onnx')
        if dest.exists():
            verify(dest,expected)
            continue
        print('Downloading', name, flush=True)
        temp=dest.with_suffix('.part')
        with urlopen(BASE+remote,timeout=180) as response,temp.open('wb') as out:
            shutil.copyfileobj(response,out,1024*1024)
        verify(temp,expected)
        temp.rename(dest)

if __name__=='__main__':
    main(Path(__file__).resolve().parents[1]/'models')

