Profile the same screen idle and during repeated interaction after warm-up. Compare CPU layout and canvas rebuilds, GC.Alloc, batches and transparent overdraw. Identify device and capture conditions. Label hypotheses when measurements are unavailable.

Trace dirty elements first. Avoid unchanged text assignments and repeated layout forcing. Check masks and full-screen layers. Split canvases only when rebuild savings outweigh extra batches. Verify atlas and material compatibility. Check recycled rows for stale visuals and listeners.
