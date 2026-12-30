from pathlib import Path
import sys

EXTENSIONS = {'.'+s for s in 'png jpg jpeg jpe jfif webp bmp dib gif tif tiff heic heif avif apng ico icns psd tga dds jp2 j2k jpf jpx pcx ppm pgm pbm pnm qoi mpo xbm xpm'.split()}

def images(folder):
    return sorted(p for p in folder.iterdir() if p.suffix.lower() in EXTENSIONS and p.is_file())

def load_image(path):
    from PIL import Image, ImageOps
    if path.suffix.lower() in ('.heic','.heif'):
        from pillow_heif import register_heif_opener
        register_heif_opener()
    with Image.open(path) as src:
        if src.width*src.height>50000000:
            raise ValueError('超过 5000 万像素')
        return ImageOps.exif_transpose(src).convert('RGBA')

if __name__=='__main__':
    with load_image(Path(sys.argv[1])) as im:
        im.save(sys.stdout.buffer,format='PNG',compress_level=1)
