const BYTES_PER_MEGABYTE = 1_048_576
const BYTES_PER_KILOBYTE = 1024

/** Bytes as megabytes (1 MB = 1,048,576 bytes); `0` when the size is not a positive number. */
export const bytesToMegabytes = (bytes: number): number => (Number.isFinite(bytes) && bytes > 0 ? bytes / BYTES_PER_MEGABYTE : 0)

/** Megabytes as whole bytes, the unit of `File.size`; `0` when the size is not a positive number. */
export const megabytesToBytes = (megabytes: number): number => (Number.isFinite(megabytes) && megabytes > 0 ? Math.round(megabytes * BYTES_PER_MEGABYTE) : 0)

/** `2.5 MB` from one megabyte up, otherwise whole kilobytes (`12 KB`, never less than `1 KB`). */
export const formatFileSize = (bytes: number): string =>
  bytes >= BYTES_PER_MEGABYTE ? `${bytesToMegabytes(bytes).toFixed(1)} MB` : `${String(Math.max(1, Math.round(bytes / BYTES_PER_KILOBYTE)))} KB`
