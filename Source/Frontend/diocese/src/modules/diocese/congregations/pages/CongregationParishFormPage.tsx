import { useState } from 'react'
import { zodResolver } from '@hookform/resolvers/zod'
import { Save, X } from '@app/components/icons/fontAwesome'
import { useForm, useWatch, type FieldErrors } from 'react-hook-form'
import { Navigate, useLocation, useNavigate } from 'react-router-dom'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { Form, FormActions, FormGrid, FormRequiredNote, FormSection, FormSelect, FormRichTextEditor, FormTextField, InputField } from '@app/components/formControls'
import { notify } from '@app/components/feedback'
import { PageHeader, Show, Stack } from '@app/components/layout'
import { Button, Icon } from '@app/components/ui'
import { appConfig } from '@app/config/app.config'
import { useDebounce } from '@app/hooks/useDebounce'
import { collectFieldErrorMessages } from '@app/utilities/formErrors'
import { toPositiveInt } from '@app/utilities/valueConvert'
import { useRecordWriteAccess } from '../hooks/useCongregationApprovals'
import { useCongregationParishOptions, useSaveCongregationParish } from '../hooks/useCongregationDetails'
import type { CongregationParishFormValues, CongregationParishLink } from '../types/Congregation.types'
import {
  EMPTY_PARISH_LINK,
  LINK_KIND_ENTRUSTED_VALUE,
  congregationRecordRoute,
  isPortalManagedForm,
  linkKindOptions,
  recordFromState,
  recordReturnTarget,
  recordStateFromLocation,
  toParishFields,
  toParishFormValues,
  toParishOptions,
  type CongregationKindConfig,
  type CongregationRecordState,
} from '../utils/congregationUtils'
import { CONGREGATION_DETAIL_LIMITS, congregationParishSchema } from '../validators/Congregation.validator'

/**
 * Add Parish and Edit Parish: the parish (searched on the server among the parishes of the diocese the congregation is not yet linked with; read only on an edit), the link
 * (Entrusted on the Men menu only), the start date, the agreement end of an Entrusted link and notes. Save and Cancel return to the Parishes tab of Congregation Details.
 */
function ParishLinkForm({ kind, target, link }: { kind: CongregationKindConfig; target: CongregationRecordState; link?: CongregationParishLink }) {
  //#region Hooks
  const navigate = useNavigate()
  const canWrite = useRecordWriteAccess(kind, target.presenceId, isPortalManagedForm('parish'))
  const save = useSaveCongregationParish(kind, target.presenceId, link?.id)
  //#endregion

  //#region States
  const [formError, setFormError] = useState<string>()
  const [search, setSearch] = useState('')
  //#endregion

  //#region Form
  const { control, handleSubmit, formState: { isDirty, isSubmitting } } = useForm<CongregationParishFormValues>({ mode: 'onChange', resolver: zodResolver(congregationParishSchema), defaultValues: link ? toParishFormValues(link) : EMPTY_PARISH_LINK })
  const linkKind = useWatch({ control, name: 'linkKind' })
  const debouncedSearch = useDebounce(search, appConfig.searchDebounceMs)
  const parishes = useCongregationParishOptions(kind, target.presenceId, debouncedSearch, link === undefined)
  //#endregion

  //#region Functions
  const pageTitle = link ? 'Edit Parish' : 'Add Parish'
  const parishOptions = toParishOptions(parishes.data ?? [])
  const goBack = () => {
    const back = recordReturnTarget(kind, 'parish', target)
    void navigate(back.path, { state: back.state })
  }
  //#endregion

  //#region Handlers
  const handleValid = async (values: CongregationParishFormValues) => {
    setFormError(undefined)
    try {
      notify.result(pageTitle, await save.mutateAsync({ parishId: toPositiveInt(values.parishId) ?? 0, fields: toParishFields(values) }))
      goBack()
    } catch (e) {
      setFormError(errorMessage(e))
    }
  }

  const handleInvalid = (errors: FieldErrors<CongregationParishFormValues>) => {
    notify.error(pageTitle, collectFieldErrorMessages(errors))
  }

  const submit = handleSubmit(handleValid, handleInvalid)
  //#endregion

  //#region Render
  return (
    <Stack gap={6}>
      <PageHeader id="txtPageTitle" title={pageTitle} />
      <Form id={`form${kind.label}Parish`} onSubmit={(e) => { void submit(e) }} error={formError} errorTitle={pageTitle} dirty={isDirty} submitting={isSubmitting} readOnly={!canWrite}>
        <FormRequiredNote id="txtRequiredNote" />
        <FormSection id="sectionParishLink" title="Parish Link">
          <FormGrid cols={3}>
            {link ? (
              <InputField id="txtLinkParish" label="Parish" value={link.parishName} readOnly disabled />
            ) : (
              <FormSelect id="ddlLinkParish" control={control} name="parishId" label="Parish" required placeholder="Select parish" options={parishOptions} onSearch={setSearch} loading={parishes.isFetching} />
            )}
            <FormSelect id="ddlLinkKind" control={control} name="linkKind" label="Link" required placeholder="Select link" options={linkKindOptions(kind)} />
            <FormTextField id="dtpLinkStartedOn" control={control} name="startedOn" label="Started On" type="date" explainYearRange required autoFocus placeholder="Select started on" />
            <Show when={linkKind === LINK_KIND_ENTRUSTED_VALUE}>
              <FormTextField id="dtpLinkAgreementValidTo" control={control} name="agreementValidTo" label="Agreement Valid To" type="date" explainYearRange placeholder="Select agreement valid to" />
            </Show>
          </FormGrid>
        </FormSection>

        <FormSection id="sectionNotes" title="Notes">
          <FormRichTextEditor id="txtaLinkNotes" control={control} name="notes" label="Notes" placeholder="Enter notes" maxLength={CONGREGATION_DETAIL_LIMITS.notes} minHeight={140} />
        </FormSection>

        <FormActions>
          <Show when={canWrite}>
            <Button id={`btnSave${kind.label}Parish`} type="submit" variant="primary" startIcon={<Icon as={Save} />} loading={isSubmitting}>Save</Button>
          </Show>
          <Button id={`btnCancel${kind.label}Parish`} variant="outline" startIcon={<Icon as={X} />} onClick={goBack}>Cancel</Button>
        </FormActions>
      </Form>
    </Stack>
  )
  //#endregion
}

/**
 * The page of `/add-religious-men-congregation-parish`, `/edit-religious-men-congregation-parish` and their Women routes: the type and the mode from the route; the presence id and,
 * on an edit, the link id with its row (there is no read-one call) from `location.state`.
 */
export default function CongregationParishFormPage() {
  const location = useLocation()
  const route = congregationRecordRoute(location.pathname, 'parish')
  const target = recordStateFromLocation(location.state)
  if (!route) return <Navigate to="/" replace />
  if (!target) return <Navigate to={route.kind.path} replace />
  const link = route.mode === 'edit' ? recordFromState<CongregationParishLink>(target) : undefined
  if (route.mode === 'edit' && !link) {
    const back = recordReturnTarget(route.kind, 'parish', target)
    return <Navigate to={back.path} state={back.state} replace />
  }
  const scoped = { presenceId: target.presenceId, id: link?.id }
  return <ParishLinkForm key={`${route.kind.key}-${String(scoped.presenceId)}-${String(scoped.id ?? 0)}`} kind={route.kind} target={scoped} link={link} />
}
