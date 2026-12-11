import { useEffect, useMemo, useState } from 'react'
import { zodResolver } from '@hookform/resolvers/zod'
import { useForm, useWatch } from 'react-hook-form'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { notify } from '@app/components/feedback'
import { collectFieldErrorMessages } from '@app/utilities/formErrors'
import type { NewSiteValues, Placement, PlacementFormValues } from '../types/Internships.types'
import { EMPTY_SITE_VALUES, toPlacementFormValues, toPlacementInput, toSiteInput } from '../utils/internshipsUtils'
import { newSiteSchema, placementSchema } from '../validators/Internships.validator'
import { useAddSite, usePlacementLookups, useSavePlacement } from './useInternships'

const TITLE = 'Internships'

export interface UsePlacementFormOptions {
  /** The placement to edit (Proposed only), or null for a new one. */
  placement: Placement | null
  /** The form is shown: each time it opens, the fields start again from the placement (a page passes true). */
  open: boolean
  /** The placement was saved; the id of a new placement. */
  onSaved: (id: number | undefined) => void
}

/**
 * The state of the New Placement / Edit Placement form, used by the New Placement and Edit Placement page (`PlacementFormPage`): the placement form, the inline Add New Site
 * form, the lookups, the supervisor filled in from the chosen site, and the two saves (the API's message in a toast; a failed save shows on the form).
 */
export function usePlacementForm({ placement, open, onSaved }: UsePlacementFormOptions) {
  //#region Hooks
  const { data: lookups } = usePlacementLookups()
  const save = useSavePlacement()
  const addSite = useAddSite()
  //#endregion

  //#region States
  const [error, setError] = useState<string>()
  const [addingSite, setAddingSite] = useState(false)
  //#endregion

  //#region Form
  const title = placement ? 'Edit Placement' : 'New Placement'
  const form = useForm<PlacementFormValues>({ resolver: zodResolver(placementSchema), mode: 'onBlur', defaultValues: toPlacementFormValues(placement) })
  const { control, handleSubmit, reset, setValue } = form
  const siteForm = useForm<NewSiteValues>({ resolver: zodResolver(newSiteSchema), mode: 'onBlur', defaultValues: EMPTY_SITE_VALUES })
  const { reset: resetSite } = siteForm
  const siteId = useWatch({ control, name: 'siteId' })
  const sites = useMemo(() => lookups?.sites ?? [], [lookups])
  const types = lookups?.placementTypes ?? []
  //#endregion

  //#region Effects
  useEffect(() => {
    if (open) {
      reset(toPlacementFormValues(placement))
      resetSite(EMPTY_SITE_VALUES)
      setAddingSite(false)
      setError(undefined)
    }
  }, [open, placement, reset, resetSite])

  // Choosing another site fills in its supervisor (the placement's own supervisor stays while its site is unchanged).
  useEffect(() => {
    const site = sites.find((item) => String(item.id) === siteId)
    if (!site || (placement && String(placement.siteId) === siteId)) return
    setValue('supervisorName', site.supervisorName ?? '')
    setValue('supervisorEmail', site.supervisorEmail ?? '')
    setValue('supervisorPhone', site.supervisorPhone ?? '')
  }, [siteId, sites, placement, setValue])
  //#endregion

  //#region Handlers
  const submit = handleSubmit((values) => {
    setError(undefined)
    save.mutate({ id: placement?.id ?? null, input: toPlacementInput(values) }, {
      onSuccess: (result) => { notify.result(TITLE, result); onSaved(result.data ?? undefined) },
      onError: (e) => { setError(errorMessage(e)) },
    })
  }, (errors) => { notify.error(title, collectFieldErrorMessages(errors)) })

  const submitSite = siteForm.handleSubmit((values) => {
    addSite.mutate(toSiteInput(values), {
      onSuccess: (result) => {
        notify.result('Add New Site', result)
        setValue('siteId', String(result.data), { shouldValidate: true })
        setAddingSite(false)
        resetSite(EMPTY_SITE_VALUES)
      },
      onError: (e) => { notify.failure('Add New Site', e) },
    })
  }, (errors) => { notify.error('Add New Site', collectFieldErrorMessages(errors)) })
  //#endregion

  return {
    title,
    lookups,
    control,
    isDirty: form.formState.isDirty,
    siteForm,
    sites,
    types,
    error,
    addingSite,
    toggleAddingSite: () => { setAddingSite((value) => !value) },
    closeAddingSite: () => { setAddingSite(false) },
    submit,
    submitSite,
    saving: save.isPending,
    savingSite: addSite.isPending,
  }
}

/** What `usePlacementForm` gives the form sections and the frame around them. */
export type PlacementFormState = ReturnType<typeof usePlacementForm>
