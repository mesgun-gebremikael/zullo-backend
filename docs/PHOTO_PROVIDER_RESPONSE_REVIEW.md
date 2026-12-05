# Bounded photo-provider responses — 2026-12-05

The photo provider previously used the default `HttpClient` completion mode, which buffers the entire response before returning. Calling `LoadIntoBufferAsync(128KB)` afterwards did not impose the intended cap on an already-buffered response. A regression using a valid resource JSON followed by oversized whitespace reproduced acceptance before the fix.

Provider requests now use `ResponseHeadersRead`. The response parser rejects an oversized declared length and independently caps bytes read from unknown-length/chunked streams at128KB. Oversized responses stop reading and dispose the response; no image URL is accepted. JSON depth, provider ownership and canonical delivery validation remain unchanged.

A linked deadline covers the complete upload/inspection/deletion operation, including streamed response reads, using the existing50-second maximum or a shorter configured client timeout. Nested inspection inherits the outer deadline. Caller cancellation still stops the read. Stream I/O and malformed response failures become a safe provider code; technical/provider diagnostics are not surfaced as customer text or retained in an exception chain.

Regression coverage includes valid-but-oversized JSON, unknown-length oversized streams with bounded consumption, cancellation during a stalled body, deadline after headers, and safe classification of body I/O errors. Existing signed upload, owner/asset verification, deletion confirmation and lifecycle tests remain in the full backend suite.

All tests use synthetic in-memory HTTP responses. No external provider request, photo upload/deletion, paid activation, schema change or deployment was performed. Real-device/provider validation remains separate.
