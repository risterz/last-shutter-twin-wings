#!/usr/bin/env python3
"""Refresh the eight legacy shop UV cells without altering building/safety print.

Default invocation in a project checkout (requires Python and Pillow):
    python ArtSources/ParodyDirectory/refresh_legacy_panels.py

Reads the eight current artist-authored StorefrontBrands banners. The physical atlas
layout predates the newer directory order; index here is UV cell, NOT shop/route ID.
The other eight cells (pharmacy, exit, closed notices, etc.) are preserved pixel-for-pixel.
"""
import argparse
from pathlib import Path
from PIL import Image, ImageOps

SHOP_KEYS=('Watsons','ZusCoffee','Popular','FamilyMart','Padini','MrDiy','Tealive','SecretRecipe')
TW,TH=1024,256

def recompose(original, panel_roots, output):
    with Image.open(original) as src:
        if src.size != (2048, 2048) or src.mode != 'RGB':
            raise ValueError(f'Unexpected source atlas: {src.size!s} / {src.mode}')
        canvas=src.copy()
    for i,key in enumerate(SHOP_KEYS):
        matches=[p/(key+'.png') for p in panel_roots if (p/(key+'.png')).is_file()]
        if len(matches)!=1:
            raise ValueError(f'Expected one current {key} sign; found {len(matches)}')
        with Image.open(matches[0]) as src:
            if src.size!=(1200,256) or src.mode!='RGB':
                raise ValueError(f'Unexpected banner dimensions or mode: {matches[0]}')
            fit=ImageOps.contain(src,(TW,TH),Image.Resampling.LANCZOS)
            tile=Image.new('RGB',(TW,TH), src.getpixel((0,0)))
            tile.paste(fit,((TW-fit.width)//2,(TH-fit.height)//2))
            canvas.paste(tile,(TW*(i%2),TH*(i//2)))
    output.parent.mkdir(parents=True,exist_ok=True)
    canvas.save(output,format='PNG',compress_level=9)

def main():
    project=Path(__file__).resolve().parents[2]; res=project/'Assets/Resources'
    cli=argparse.ArgumentParser(description=__doc__)
    cli.add_argument('--atlas',type=Path,default=res/'Corridor/Signs.png')
    cli.add_argument('--panels',nargs='+',type=Path,default=[res/'StorefrontBrands'])
    cli.add_argument('--output',type=Path,default=res/'Corridor/Signs.png')
    args=cli.parse_args()
    recompose(args.atlas,args.panels,args.output)

if __name__=='__main__':
    main()
