/** An institute as the list and the edit form receive it (`InstituteResult`): `manageBy` is 1 (Religious Men) or 2 (Religious Women). */
export interface Institute {
  id: number
  code: string
  name: string
  manageBy: number
  isActive: boolean
}

/** What the institute form sends (`InstituteBaseDTO`); `id` only on an update. */
export interface InstituteInput {
  code: string
  name: string
  manageBy: number
  isActive: boolean
}

/** The values of the institute form: every field is text (the selects hold `'1'`, `'2'` and `'1'`, `'0'`); `toInput` of the module turns them into the API body. */
export interface InstituteFormValues {
  code: string
  name: string
  manageBy: string
  isActive: string
}
