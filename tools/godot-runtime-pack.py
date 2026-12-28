#!/usr/bin/env python3
"""The .NET runtime of this Mac as the package a build of the Godot version asks for, made from the one the tools already use.

A program made with Godot carries its own .NET runtime. dotnet would fetch it from the internet; it is on the disk already, inside the
.NET that comes with Unity (tools/godot.sh), so it is packed from there. Started by tools/godot-build.sh.

    godot-runtime-pack.py <.NET folder> <folder for the package>
"""
import glob
import os
import re
import sys
import zipfile

RID, FRAMEWORK, TARGET = 'osx-arm64', 'Microsoft.NETCore.App', 'net10.0'


def tokens(dotnet):
    """The public key token of every assembly that the reference list names."""
    listed = open(glob.glob(f'{dotnet}/packs/{FRAMEWORK}.Ref/*/data/FrameworkList.xml')[0], encoding='utf-8').read()
    return dict(re.findall(r'AssemblyName="([^"]+)" PublicKeyToken="([^"]+)"', listed))


def main(dotnet, folder):
    shared = sorted(glob.glob(f'{dotnet}/shared/{FRAMEWORK}/10.*'))[-1]
    version, name = os.path.basename(shared), f'{FRAMEWORK}.Runtime.{RID}'
    made = f'{folder}/{name}.{version}.nupkg'
    if os.path.exists(made):
        return
    known, rows, files = tokens(dotnet), [], []
    for path in sorted(glob.glob(f'{shared}/*')) + glob.glob(f'{dotnet}/host/fxr/{version}/*.dylib'):
        file = os.path.basename(path)
        stem, kind = os.path.splitext(file)
        if kind == '.dll':
            to = f'runtimes/{RID}/lib/{TARGET}/{file}'
            rows.append(f'<File Type="Managed" Path="{to}" AssemblyName="{stem}" PublicKeyToken="{known.get(stem, "b03f5f7f11d50a3a")}" AssemblyVersion="10.0.0.0" FileVersion="{version}.0" />')
        elif kind == '.dylib':
            to = f'runtimes/{RID}/native/{file}'
            rows.append(f'<File Type="Native" Path="{to}" FileVersion="0.0.0.0" />')
        else:
            continue
        files.append((path, to))
    os.makedirs(folder, exist_ok=True)
    with zipfile.ZipFile(made, 'w', zipfile.ZIP_DEFLATED) as pack:
        pack.writestr(f'{name}.nuspec', '<?xml version="1.0" encoding="utf-8"?>\n<package xmlns="http://schemas.microsoft.com/packaging/2013/05/nuspec.xsd"><metadata>'
                      f'<id>{name}</id><version>{version}</version><authors>Microsoft</authors><description>The .NET runtime of this computer, packed from its disk.</description>'
                      '<packageTypes><packageType name="DotnetPlatform" /></packageTypes></metadata></package>')
        pack.writestr('data/RuntimeList.xml', f'<FileList TargetFrameworkIdentifier=".NETCoreApp" TargetFrameworkVersion="10.0" FrameworkName="{FRAMEWORK}" Name=".NET Runtime">\n  '
                      + '\n  '.join(rows) + '\n</FileList>\n')
        for path, to in files:
            pack.write(path, to)
    print('packed', made)


main(sys.argv[1].rstrip('/'), sys.argv[2])
