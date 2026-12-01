/** True when an event is chosen in the picker (the tree is read only then; the API checks that the caller may see the event). */
export const isEventChosen = (value: string): boolean => value.trim() !== ''
