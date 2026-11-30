import { createContext, useContext } from 'react'

/** True inside a `FilterBar` with `fit`: a `Select` there takes the width of its longest text (label, placeholder or option) instead of a full grid column. */
export const FilterBarFitContext = createContext(false)

/** Whether the control is inside a `FilterBar` with `fit`. */
export const useFilterBarFit = (): boolean => useContext(FilterBarFitContext)

/** True inside a `FilterBar` with `tight`: its fields reserve a short message line (8 px, not 20 px) under the control, so the filter row has only a small space beneath it. */
export const FilterBarTightContext = createContext(false)

/** Whether the control is inside a `FilterBar` with `tight`. */
export const useFilterBarTight = (): boolean => useContext(FilterBarTightContext)

/** Room a select needs beside its text: the padding, the clear button and the chevron. */
const FIT_CONTROL_ROOM = '5rem'

/** The smallest width a fitted select takes, so a short list (Yes / No) still reads as a field. */
const FIT_MIN_CHARS = 8

/** The CSS width of a fitted select: the longest of the given texts in `ch`, plus the room for the padding and the icons. */
export const fitWidth = (texts: readonly (string | undefined)[]): string => {
  const longest = texts.reduce((max, text) => Math.max(max, text?.length ?? 0), FIT_MIN_CHARS)
  return `calc(${String(longest)}ch + ${FIT_CONTROL_ROOM})`
}
