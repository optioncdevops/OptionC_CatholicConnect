/** A value of a multipart field: text, number, boolean or a file (a `File` is sent as a part); an empty one is left out. */
export type FormValue = string | number | boolean | File | null | undefined

/**
 * The multipart body of a save: every field by the name it is given, an optional field only when it has a value (the API reads an empty
 * string as "not given"), numbers and booleans as text (`true` / `false`), a file as a file part, and an array as the same field repeated
 * once per element (in order, an empty element left out).
 */
export const toFormData = (fields: Record<string, FormValue | readonly FormValue[]>): FormData => {
  const body = new FormData()
  for (const [name, value] of Object.entries(fields)) {
    const values: readonly FormValue[] = Array.isArray(value) ? (value as readonly FormValue[]) : [value as FormValue]
    for (const item of values) {
      if (item === null || item === undefined || item === '') continue
      body.append(name, item instanceof File ? item : String(item))
    }
  }
  return body
}
