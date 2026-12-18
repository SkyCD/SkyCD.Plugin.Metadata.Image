[![License](https://img.shields.io/github/license/SkyCD/SkyCD.Plugin.Metadata.Image?style=flat-square)](LICENSE)
[![Latest release](https://img.shields.io/github/v/release/SkyCD/SkyCD.Plugin.Metadata.Image?style=flat-square)](https://github.com/SkyCD/SkyCD.Plugin.Metadata.Image/releases)
[![Build status](https://img.shields.io/github/actions/workflow/status/SkyCD/SkyCD.Plugin.Metadata.Image/plugin-tests.yml?branch=main&style=flat-square)](https://github.com/SkyCD/SkyCD.Plugin.Metadata.Image/actions/workflows/plugin-tests.yml?branch=main)
[![Downloads](https://img.shields.io/github/downloads/SkyCD/SkyCD.Plugin.Metadata.Image/total?style=flat-square)](https://github.com/SkyCD/SkyCD.Plugin.Metadata.Image/releases)
[![SkyCD v3.0+](https://img.shields.io/badge/SkyCD-v3.0%2B-blue?style=flat-square)](https://github.com/SkyCD/SkyCD/releases)

# Image Preview and Metadata

SkyCD reads the details your pictures and art files already carry and keeps them in your catalog: the size in pixels, the file format, the keywords, caption and star rating stored inside the file, the moment the photo was taken, and, for camera RAW files, the camera, lens, ISO, aperture and shutter speed. It also generates the small preview picture shown for each item, so your catalog displays real thumbnails instead of generic icons. SkyCD only ever reads these files; it never edits, converts or re-saves them.

## Installation

### From the SkyCD marketplace (recommended)

1. Open SkyCD and go to **Options → Plugins**.
2. Search for "Image Preview and Metadata" in the marketplace and choose **Install**.
3. SkyCD activates the plugin; restart is not required.

Keywords and ratings that live in an XMP sidecar file (`.xmp`) next to a photo are read by the separate **XMP Sidecar Metadata** plugin. Install both if you keep sidecars; SkyCD prompts to enable the XMP provider when it is installed but switched off.

### Manual installation

1. Download the latest `SkyCD.Plugin.Metadata.Image.<version>.nupkg` from the [releases page](https://github.com/SkyCD/SkyCD.Plugin.Metadata.Image/releases).
2. A `.nupkg` file is a ZIP archive: extract it and copy the contents of its `lib/` folder into a new folder under your SkyCD plugin folder (set under **Options → Plugins → Plugin folder**).
3. In **Options → Plugins**, rescan the plugin folder if SkyCD does not pick the plugin up.

The plugin is also published to the SkyCD marketplace feed and to the SkyCD GitHub Packages NuGet feed, so a private deployment can install it from either.

## Usage

1. Install the plugin as above. It adds no window of its own; it works while SkyCD reads your catalog.
2. Leave **Options → Events → When new item found → Include metadata** checked (it is on by default). This is the switch that asks SkyCD to read details from each file it finds.
3. Add a folder of pictures: **Add To List → From Folder** and pick a folder such as `D:\Photos\2024`, or drop the folder onto the SkyCD window. While scanning, SkyCD reads every supported file (`.jpg`, `.jpeg`, `.png`, `.webp`, `.gif`, `.bmp`, `.ico`, the HEIF/AVIF and container formats listed below) and records what each one carries.
4. Select an entry and press **Alt+Enter** (or the **Properties** toolbar button). The **Properties** tab now lists the recorded values, for example `Width: 4032`, `Height: 3024`, `Format: jpeg`, `Captured at: 2024-03-11 09:14 +02:00`, `Tags: wedding; Anna; church`, `Rating: 4`, `Camera make: Canon`, `Camera model: Canon EOS R6`, `Lens model: RF24-70mm F2.8`, `Iso: 400`, `Aperture: 2.8`, `Exposure time: 0.004`, `Software: GIMP 2.10`. Fields a file does not carry are left out, so a short list means "the file never said", not "the value is zero".
5. Sizes are reported as displayed: a photo stored sideways but flagged to be shown upright reports the size you see, and the stored orientation plus the rotation needed to reach it are recorded alongside it.
6. Switch the browser to **Tiles**, **Small Icons** or **Large Icons** (toolbar toggles, or the **View** menu) to see the preview picture generated for each item. Animated files are previewed by their first frame, while the frame count stays available in the properties.

## Supported formats

- [JPEG (`.jpg`, `.jpeg`)](https://jpeg.org/jpeg/)
- [PNG (`.png`)](https://www.w3.org/TR/png-3/)
- [WebP (`.webp`)](https://developers.google.com/speed/webp/docs/riff_container)
- [GIF (`.gif`)](https://www.w3.org/Graphics/GIF/spec-gif89a.txt)
- [Windows Bitmap (`.bmp`)](https://learn.microsoft.com/en-us/windows/win32/gdi/bitmap-storage)
- [Windows Icon (`.ico`)](https://learn.microsoft.com/en-us/previous-versions/ms997538(v=msdn.10))
- [HEIF/HEIC (`.heic`, `.heif`)](https://www.loc.gov/preservation/digital/formats/fdd/fdd000525.shtml) — claimed only when the bundled native image codec reports HEIF decoding support
- [AVIF (`.avif`)](https://aomediacodec.github.io/av1-avif/) — claimed only when the bundled native image codec reports AVIF decoding support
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

TIFF files report their tags only (their pixel data is not decoded), and the art-file formats rely on a preview stored inside the document or produced by the bundled decoders. HEIF/HEIC and AVIF availability depends on the native decoder bundled for the current platform; when it is absent those files are skipped rather than failing. HEIC and HEIF containers are reported with the `heif` format value.

## License

[MIT](LICENSE). Bundled dependencies retain their own licenses:

- [Magick.NET-Q8-AnyCPU](third-party-licenses/Magick.NET-Q8-AnyCPU) (Apache-2.0)
- [MetadataExtractor](third-party-licenses/MetadataExtractor) (Apache-2.0)
- [PdfPig](third-party-licenses/PdfPig) (Apache-2.0)

## Contributing

- Report bugs and request features through [GitHub Issues](https://github.com/SkyCD/SkyCD.Plugin.Metadata.Image/issues).
- To fix a bug or add a feature, fork the repository and open a pull request against `main`.
- Development setup: install the current .NET SDK (the version this repository pins is in `global.json`). The plugin builds from the published `SkyCD.SDK` package, so no SkyCD checkout is needed. Restore only requires access to the SkyCD GitHub Packages feed configured in `NuGet.Config`.
- Build and test: `dotnet build src/SkyCD.Plugin.Metadata.Image/SkyCD.Plugin.Metadata.Image.csproj -c Release` and `dotnet test tests/SkyCD.Plugin.Metadata.Image.Tests/SkyCD.Plugin.Metadata.Image.Tests.csproj -c Release`.

Image receives its embedded XMP reader from XMP Sidecar Metadata through SkyCD's
plugin service container. When it is available, XMP title, author, rights,
creation/capture dates and creator tool stored inside images, TIFF-based
containers and SVG files are recorded alongside their tags, caption and rating.
Install both plugins and enable Image. SkyCD prompts to enable the XMP provider
if it is installed but disabled.