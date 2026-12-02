# ChihiroImage

**ChihiroImage** is an experimental .NET library for encoding, decoding, and processing game textures!! It supports block compression, indexed textures, multiple pixel formats, and console-specific operations such as swizzling and endianness handling, independently of any game-specific file container.

> **API:** `AlterImage` is the primary interface for texture encoding, decoding, and configuration. It centralizes pixel formats, console-specific settings, endianness, and swizzling to ensure textures are processed correctly. Direct access to individual codec classes is currently available but not recommended, and is planned to be restricted in future releases.

## Requirements

- .NET 10 SDK
- `SixLabors.ImageSharp` **3.0.0** (currently referenced in `ChihiroImage.csproj`)

ImageSharp is a **temporary dependency**, currently used for indexed-texture quantization and some PNG/ImageSharp convenience methods, the long-term goal is to reduce or remove this dependency.

**Dependency notice:** ImageSharp 3.0.0 is covered by the [Six Labors Split License](https://sixlabors.com/posts/license-changes/), using this version does not remove the license terms.

## Features

- Block compression: DXT1, DXT1Opaque, DXT2, DXT3, DXT4, DXT5, BC7 (`DXT7` in the enum), and BC5/ATI2
- Indexed4 and Indexed8 textures, including palette generation
- Multiple direct pixel formats, such as RGBA8888, RGB565, and ARGB1555
- Little-endian and big-endian pixel formats
- PlayStation Vita swizzle support
- `AlterImage` API for selecting formats, encoding, decoding, and configuring texture data

See `Core/Enum.cs` and `Core/Factory/TextureFormatFactory.cs` for the format identifiers and available implementations.

Game-specific container readers and writers (for example, SHTX and TM2) are **not included** in this repository.

## Build

```bash
dotnet build ChihiroImage.slnx -c Release
```

## Usage

All examples below use `AlterImage` for the texture conversion. Input pixel data must be **RGBA8888**, with four bytes per pixel in R, G, B, A order, ImageSharp is used only to read the example PNG files.
### DXT5 — Encode and decode

```csharp
using ChihiroImage;
using SixLabors.ImageSharp;
using SixLabors.ImageSharp.PixelFormats;

using Image<Rgba32> image = Image.Load<Rgba32>("input.png");
int width = image.Width;
int height = image.Height;
byte[] rgba = new byte[checked(width * height * 4)];
image.CopyPixelDataTo(rgba);

var encoder = new AlterImage(rgba, width, height)
    .SetTextureFormat(PixelFormatType.DXT5);

byte[] compressed = encoder.Encode();

var decoder = new AlterImage(compressed, width, height)
    .SetTextureFormat(PixelFormatType.DXT5);

byte[] decoded = decoder.Decode(); // RGBA8888

using Image<Rgba32> recovered = Image.LoadPixelData<Rgba32>(decoded, width, height);
recovered.SaveAsPng("dxt5_decoded.png");
```

DXT/BC compression is **lossy**, so `decoded` will generally differ from the original `rgba`.

**Current limitation:** `AlterImage.Encode()` uses `CompressionQuality.Fast` for block compression, although individual codecs implement additional quality settings, `AlterImage` does not yet expose a quality parameter.

### Indexed Textures — Encoding and Decoding Example

ChihiroImage supports indexed textures, where each pixel stores an index referencing a color in a separate palette rather than storing its RGBA values directly.

The library currently supports two indexed formats:

- **Indexed4:** 4 bits per pixel, supporting up to 16 palette colors.
- **Indexed8:** 8 bits per pixel, supporting up to 256 palette colors.

Both formats follow the same encoding and decoding process through `AlterImage`. The palette is stored separately from the indexed pixel data and must be preserved for correct decoding.

The following example demonstrates **Indexed4**, but the same approach applies to Indexed8 by changing `PixelFormatType.Indexed4` to `PixelFormatType.Indexed8`.

```csharp
using ChihiroImage;
using SixLabors.ImageSharp;
using SixLabors.ImageSharp.PixelFormats;

using Image<Rgba32> image = Image.Load<Rgba32>("input.png");

int width = image.Width;
int height = image.Height;

byte[] rgba = new byte[checked(width * height * 4)];
image.CopyPixelDataTo(rgba);

// Encode an indexed texture.
var encoder = new AlterImage(rgba, width, height)
    .SetTextureFormat(PixelFormatType.Indexed4)
    .SetPaletteFormat(PixelFormatType.RGBA8888);

byte[] indices = encoder.Encode();
byte[] palette = encoder.Palette ?? throw new InvalidOperationException("Indexed palette was not generated.");

// Save both buffers in the layout expected by your game or container.
File.WriteAllBytes("texture.indices", indices);
File.WriteAllBytes("texture.palette", palette);

// Decode the indexed texture using its palette.
var decoder = new AlterImage(indices, width, height)
    .SetTextureFormat(PixelFormatType.Indexed4)
    .SetPaletteFormat(PixelFormatType.RGBA8888);

byte[] decoded = decoder.Decode(palette);

// Save the decoded RGBA8888 image.
using Image<Rgba32> recovered = Image.LoadPixelData<Rgba32>(decoded, width, height);

recovered.SaveAsPng("indexed_decoded.png");
```

#### Palette Configuration

In this example, the palette uses **RGBA8888**. Other supported palette formats can be configured using `SetPaletteFormat()` according to the target game's requirements.

The palette and indexed data must be stored and loaded using the format and layout expected by the game or texture container.

#### Important Notes

- **Indexed4** stores two 4-bit indices per byte, with the low nibble first. In the current implementation, rows are packed independently, so odd-width images contain an unused nibble at the end of each row.
- **Indexed8** stores one 8-bit index per byte.
- Encoding may reduce the number of colors in the original image to fit the selected palette size.
- Generated palettes are not guaranteed to match an existing game's palette. Exact palette-preserving re-encoding is not currently exposed through `AlterImage`.
### Texture configuration

`AlterImage` also supports optional console, swizzle, and endian configuration:

```csharp
var texture = new AlterImage(rgba, width, height)
    .SetTextureFormat(PixelFormatType.RGBA8888)
    .SetConsole(ConsoleType.PSVITA)
    .SetSwizzleType(SwizzleType.Swizzled)
    .SetEndian(EndianType.LittleEndian);

byte[] encoded = texture.Encode();
```

Swizzle support varies by console and format, configure these options only when they match the source texture layout.

## Acknowledgements

ChihiroImage would not exist without the projects and developers who helped inspire its creation :)

- **[Scarlet](https://github.com/xdanieldzd/Scarlet), by xdaniel (Daniel R.)** — One of the main inspirations behind ChihiroImage, although no code from Scarlet was used in this library, its discontinuation motivated me to develop my own texture processing library and continue exploring game texture formats.

- **[BCnEncoder.NET](https://github.com/Nominom/BCnEncoder.NET), by Nominom** — A valuable reference for the BC7/BPTC implementation, ChihiroImage BC7 implementation was inspired by this project and includes its own modifications and adaptations rather than being a direct, identical implementation.

Special thanks to the developers behind these projects for sharing their work and contributing to the game modding and reverse-engineering communities.

## License

ChihiroImage is licensed under the [MIT License](LICENSE).

Portions of the BC7 implementation are adapted from [BCnEncoder.NET](https://github.com/Nominom/BCnEncoder.NET).
See [Third-Party Notices](THIRD_PARTY_NOTICES.md) for copyright and license information.