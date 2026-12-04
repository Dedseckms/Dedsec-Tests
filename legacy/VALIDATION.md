# Legacy validation · 4 December 2026

This is an experimental **Windows 7 SP1 target**, not a claim of successful execution on Windows 7. A Windows 7 machine or VM was not available during this implementation.

- Built as .NET Framework 4.8, separately for x64 and x86. PE machine values were verified as AMD64 `0x8664` and I386 `0x014c`. A cached wrong-architecture output was caught during development; release builds now force a rebuild and verify the header before packaging.
- Extracted final portable ZIPs were run on Windows 11 using the Framework CLR. Both architectures completed eight real checks: single/multi CPU SHA-256, memory copy, allocated-memory address patterns, hardware D3D11 compute/output/timestamps, and temporary-file write/read/latency. These are local results and were not uploaded to the benchmark registry.
- The precompiled SM5 shader uses no runtime shader compiler and no DXGI 1.2 EnqueueSetEvent. Timestamp query polling has a deadline; unavailable timing does not become an invented score. The GPU process is in a kill-on-close Job Object.
- The dark monitoring screenshot is from the actual Framework executable and actual current counters. It explicitly shows Windows 11 as the host. It is not a Windows 7 screenshot or simulated benchmark.
- Setup install and uninstall completed in an isolated workspace directory on Windows 11 with Framework already installed. No Framework install was performed on the host. The bundled offline Framework installer is from Microsoft's official download, SHA-256 `0a3a390c47e639d0f7fc65b21195fee6b7f65b066f80f70c60fab191d14b7e40`, with a valid Microsoft Authenticode signature at packaging time.

Still requiring owner testing: real Windows 7 SP1 x86/x64 boot/startup; Framework installation/reboot on a clean Windows 7 system; that system's GPU/driver; and interactive test cancellation and diagnostics there. CPU/GPU temperatures, automatic thermal protection, partition/EFI management, publication and automatic updates are not implemented in the first Legacy preview.
