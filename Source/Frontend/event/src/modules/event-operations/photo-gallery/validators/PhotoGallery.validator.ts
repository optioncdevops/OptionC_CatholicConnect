import { megabytesToBytes } from '@app/utilities/fileSize'

/**
 * The photo rules of the API (`PhotoGalleryLimits`): PNG, JPEG or GIF, at most 5 MB each, 1 to 10 files and at most 9 MB per request (the gateway
 * refuses a body over 10 MB), at most 200 photos per event, a declared name of at most 100 characters. The API is authoritative.
 */
export const PHOTO_GALLERY_FILE_LIMITS = Object.freeze({
  photoMaxSizeMb: 5,
  uploadMaxSizeMb: 9,
  maxFilesPerUpload: 10,
  maxPhotosPerEvent: 200,
  maxFileNameLength: 100,
  extensions: ['png', 'jpg', 'jpeg', 'gif'],
} as const)

/** The texts of the file rules: the same as the API validator. */
export const PHOTO_GALLERY_MESSAGES = Object.freeze({
  photoRequired: 'At least one photo is required.',
  tooManyFiles: 'At most 10 photos can be uploaded at once.',
  photoSize: 'Each photo must be at most 5 MB.',
  photoType: 'Only PNG, JPEG or GIF images are allowed.',
  fileNameTooLong: 'The file name must be at most 100 characters.',
  eventFull: 'An event can have at most 200 photos.',
} as const)

/** The extension of a file name in lower case, without the dot (`''` when there is none). */
const extensionOf = (name: string): string => name.split('.').pop()?.toLowerCase() ?? ''

/** The problem with one photo file (type, size, name length), or `undefined` when it is acceptable. The upload control uses the same limits. */
export const validatePhoto = (file: File): string | undefined => {
  const allowed: readonly string[] = PHOTO_GALLERY_FILE_LIMITS.extensions
  if (!allowed.includes(extensionOf(file.name))) return PHOTO_GALLERY_MESSAGES.photoType
  if (file.size > megabytesToBytes(PHOTO_GALLERY_FILE_LIMITS.photoMaxSizeMb)) return PHOTO_GALLERY_MESSAGES.photoSize
  if (file.name.length > PHOTO_GALLERY_FILE_LIMITS.maxFileNameLength) return PHOTO_GALLERY_MESSAGES.fileNameTooLong
  return undefined
}

/** The problem with the photos chosen for an event that already holds `stored` of them, or `undefined`: 1 to 10 files, at most 200 in all, each one valid. */
export const validatePhotoBatch = (files: readonly File[], stored: number): string | undefined => {
  if (files.length === 0) return PHOTO_GALLERY_MESSAGES.photoRequired
  if (files.length > PHOTO_GALLERY_FILE_LIMITS.maxFilesPerUpload) return PHOTO_GALLERY_MESSAGES.tooManyFiles
  if (stored + files.length > PHOTO_GALLERY_FILE_LIMITS.maxPhotosPerEvent) return PHOTO_GALLERY_MESSAGES.eventFull
  for (const file of files) {
    const problem = validatePhoto(file)
    if (problem) return problem
  }
  return undefined
}

/** True when one more file still fits in a request that already holds `count` files of `bytes` bytes (at most 10 files and 9 MB per request). */
const fitsInUpload = (count: number, bytes: number, file: File): boolean =>
  count < PHOTO_GALLERY_FILE_LIMITS.maxFilesPerUpload && bytes + file.size <= megabytesToBytes(PHOTO_GALLERY_FILE_LIMITS.uploadMaxSizeMb)

/**
 * The chosen photos in requests the API and the gateway accept, in the order chosen: a new request starts when the next file would pass 10 files
 * or 9 MB. Every photo is at most 5 MB (checked first), so no request is empty.
 */
export const toUploadBatches = (files: readonly File[]): File[][] => {
  const batches: File[][] = []
  let current: File[] = []
  let bytes = 0
  for (const file of files) {
    if (current.length > 0 && !fitsInUpload(current.length, bytes, file)) {
      batches.push(current)
      current = []
      bytes = 0
    }
    current.push(file)
    bytes += file.size
  }
  if (current.length > 0) batches.push(current)
  return batches
}
