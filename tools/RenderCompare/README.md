# RenderCompare

A throwaway tool for checking that a change to the audio code did not change how songs sound. It is not part of the
solution or CI.

```powershell
dotnet run -c Release --project tools/RenderCompare -- render <folder>            # 20 seconds of 3 songs in every style, plus 3 MIDI files
dotnet run -c Release --project tools/RenderCompare -- compare <before> <after>   # peak, difference and signal-to-difference ratio per file
dotnet run -c Release --project tools/RenderCompare -- rms <before> <after>       # loudness of the sampled style
dotnet run -c Release --project tools/RenderCompare -- bands <a.f32> <b.f32>      # energy per frequency band
```

Render on the commit before the change, render again after it, then compare the two folders. A ratio above about 100 dB
means the two are the same sound to rounding error; MIDI files should be byte for byte the same.
