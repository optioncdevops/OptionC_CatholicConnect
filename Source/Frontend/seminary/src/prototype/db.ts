import { createSeed, type PrototypeDb } from './seed'

/** The in-memory database of the prototype. It is built once per page load, so every change resets on reload. */
export const db: PrototypeDb = createSeed()

/** The next free id of a list of records. */
export const nextId = (rows: readonly { id: number }[]): number => rows.reduce((max, row) => Math.max(max, row.id), 0) + 1
