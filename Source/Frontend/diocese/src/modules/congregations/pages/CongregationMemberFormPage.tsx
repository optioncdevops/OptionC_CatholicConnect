import { useState } from 'react'
import { zodResolver } from '@hookform/resolvers/zod'
import { Save, X } from '@app/components/icons/fontAwesome'
import { useForm, type FieldErrors } from 'react-hook-form'
import { Navigate, useLocation, useNavigate } from 'react-router-dom'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { Form, FormActions, FormRequiredNote, FormSection, FormSelect } from '@app/components/formControls'
import { notify } from '@app/components/feedback'
import { PageHeader, Row, Show, Stack, Text } from '@app/components/layout'
import { Button, Icon, TextLink } from '@app/components/ui'
import { appConfig } from '@app/config/app.config'
import { useDebounce } from '@app/hooks/useDebounce'
import { collectFieldErrorMessages } from '@app/utilities/formErrors'
import { useRecordWriteAccess } from '../hooks/useCongregationApprovals'
import { useAddCongregationMember, useCongregationPersonOptions } from '../hooks/useCongregationDetails'
import type { CongregationMemberAddFormValues } from '../types/Congregation.types'
import {
  EMPTY_MEMBER_ADD,
  congregationRecordRoute,
  isPortalManagedForm,
  recordReturnTarget,
  recordStateFromLocation,
  toMemberFields,
  toPersonIds,
  toPersonOptions,
  type CongregationKindConfig,
  type CongregationRecordState,
} from '../utils/congregationUtils'
import { congregationMemberAddSchema } from '../validators/Congregation.validator'
import { MemberFields } from './partials/MemberFields'

const PAGE_TITLE = 'Add Member'

/**
 * Add Member: an existing person (searched on the server among the persons of the diocese of the menu's type who are not yet members: Men the religious men, seminarians and
 * pastors, Women the religious women), with a hint to add a new person first on the person pages, and the member fields. Save and Cancel return to the Members tab of
 * Congregation Details; a refused save stays on the page with the API's message.
 */
function MemberAddForm({ kind, target }: { kind: CongregationKindConfig; target: CongregationRecordState }) {
  //#region Hooks
  const navigate = useNavigate()
  const canWrite = useRecordWriteAccess(kind, target.presenceId, isPortalManagedForm('member'))
  const save = useAddCongregationMember(kind, target.presenceId)
  //#endregion

  //#region States
  const [formError, setFormError] = useState<string>()
  const [search, setSearch] = useState('')
  //#endregion

  //#region Form
  const { control, handleSubmit, formState: { isDirty, isSubmitting } } = useForm<CongregationMemberAddFormValues>({ resolver: zodResolver(congregationMemberAddSchema), defaultValues: EMPTY_MEMBER_ADD })
  const debouncedSearch = useDebounce(search, appConfig.searchDebounceMs)
  const persons = useCongregationPersonOptions(kind, debouncedSearch)
  //#endregion

  //#region Functions
  const goBack = () => {
    const back = recordReturnTarget(kind, 'member', target)
    void navigate(back.path, { state: back.state })
  }
  //#endregion

  //#region Handlers
  const handleValid = async (values: CongregationMemberAddFormValues) => {
    setFormError(undefined)
    try {
      notify.result(PAGE_TITLE, await save.mutateAsync({ person: toPersonIds(values.person), fields: toMemberFields(values) }))
      goBack()
    } catch (e) {
      setFormError(errorMessage(e))
    }
  }

  const handleInvalid = (errors: FieldErrors<CongregationMemberAddFormValues>) => {
    notify.error(PAGE_TITLE, collectFieldErrorMessages(errors))
  }

  const submit = handleSubmit(handleValid, handleInvalid)
  //#endregion

  //#region Render
  return (
    <Stack gap={6}>
      <PageHeader id="txtPageTitle" title={PAGE_TITLE} />
      <Form id={`formAdd${kind.label}Member`} onSubmit={(e) => { void submit(e) }} error={formError} errorTitle={PAGE_TITLE} dirty={isDirty} submitting={isSubmitting} readOnly={!canWrite}>
        <FormRequiredNote id="txtRequiredNote" />
        <FormSection id="sectionMemberPerson" title="Person">
          <FormSelect id="ddlMemberPerson" control={control} name="person" label="Person" required placeholder="Search by first or last name" options={toPersonOptions(persons.data ?? [])} onSearch={setSearch} loading={persons.isFetching} />
          <Row gap={2} wrap>
            <Text id="txtMemberPersonHint" tone="muted">Not In The List? Add The Person First On</Text>
            {kind.personPages.map((page) => (
              <TextLink key={page.path} id={`lnkMemberPersonPage${page.label.replace(/\s/g, '')}`} to={page.path}>{page.label}</TextLink>
            ))}
          </Row>
        </FormSection>
        <FormSection id="sectionMember" title="Membership">
          <MemberFields control={control} autoFocus />
        </FormSection>

        <FormActions>
          <Show when={canWrite}>
            <Button id={`btnSave${kind.label}Member`} type="submit" variant="primary" startIcon={<Icon as={Save} />} loading={isSubmitting}>Save</Button>
          </Show>
          <Button id={`btnCancel${kind.label}Member`} variant="outline" startIcon={<Icon as={X} />} onClick={goBack}>Cancel</Button>
        </FormActions>
      </Form>
    </Stack>
  )
  //#endregion
}

/** The page of `/add-religious-men-congregation-member` and `/add-religious-women-congregation-member`: the type from the route, the presence id from `location.state`. */
export default function CongregationMemberFormPage() {
  const location = useLocation()
  const route = congregationRecordRoute(location.pathname, 'member')
  const target = recordStateFromLocation(location.state)
  if (!route) return <Navigate to="/" replace />
  if (!target) return <Navigate to={route.kind.path} replace />
  return <MemberAddForm key={`${route.kind.key}-${String(target.presenceId)}`} kind={route.kind} target={{ presenceId: target.presenceId }} />
}
