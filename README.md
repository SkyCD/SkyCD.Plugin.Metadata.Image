# Image Preview and Metadata for SkyCD

See image tags, dimensions and previews where supported. TIFF support reads tags, and some document formats depend on an embedded preview.

## Install and use

Open **Options → Plugins → Browse** in SkyCD 3. Search for **Image Preview and Metadata**, install it, and restart SkyCD. Scan or rescan the media you want the plugin to inspect.

## Supported formats

- [JPEG (`.jpg`, `.jpeg`)](https://jpeg.org/jpeg/)
- [PNG (`.png`)](https://www.w3.org/TR/png-3/)
- [WebP (`.webp`)](https://developers.google.com/speed/webp/docs/riff_container)
- [GIF (`.gif`)](https://www.w3.org/Graphics/GIF/spec-gif89a.txt)
- [TIFF tags (`.tif`, `.tiff`)](https://www.loc.gov/preservation/digital/formats/fdd/fdd000022.shtml)
- [Camera RAW families (`.3fr`, `.arw`, `.cr2`, `.crw`, `.crx`, `.gpr`, `.kdc`, `.nef`, `.orf`, `.pef`, `.raf`, `.rw2`, `.rwl`, `.srw`)](https://www.loc.gov/preservation/digital/formats/fdd/fdd000241.shtml)
- [Adobe Digital Negative (`.dng`)](https://www.loc.gov/preservation/digital/formats/fdd/fdd000188.shtml)
- [SVG and compressed SVG (`.svg`, `.svgz`)](https://www.w3.org/TR/SVG2/)
- [Adobe Illustrator (`.ai`)](https://helpx.adobe.com/illustrator/using/saving-artwork.html)
- [Encapsulated PostScript (`.eps`, `.epsf`, `.epsi`)](https://www.loc.gov/preservation/digital/formats/fdd/fdd000246.shtml)
- [Windows Metafile (`.wmf`)](https://learn.microsoft.com/en-us/openspecs/windows_protocols/ms-wmf/)
- [Enhanced Metafile (`.emf`)](https://learn.microsoft.com/en-us/openspecs/windows_protocols/ms-emf/)
- [Photoshop documents (`.psd`, `.psb`)](https://www.adobe.com/devnet-apps/photoshop/fileformatashtml/)
- [GIMP XCF (`.xcf`)](https://developer.gimp.org/core/standards/xcf/)
- [Krita documents (`.kra`)](https://docs.krita.org/en/general_concepts/file_formats/file_kra.html)
- [OpenRaster (`.ora`)](https://www.openraster.org/)
- [Clip Studio Paint (`.clip`)](https://help.clip-studio.com/en-us/manual_en/210_file/Save_file.htm)
- [Affinity documents and templates (`.afphoto`, `.afdesign`, `.afpub`, `.aftemplate`)](https://affinity.help/)

## Run the tests

With the .NET 10 SDK and read access to the SkyCD GitHub Packages NuGet source, run:

    dotnet test tests/SkyCD.Plugin.Metadata.Image.Tests/SkyCD.Plugin.Metadata.Image.Tests.csproj -c Release

## License

[MIT](LICENSE). Bundled dependencies retain their own licenses.

Image receives its embedded XMP reader from XMP Sidecar Metadata 0.1.3 through
SkyCD's plugin service container. Install both plugins and enable Image. SkyCD
prompts to enable the XMP provider if it is installed but disabled.
