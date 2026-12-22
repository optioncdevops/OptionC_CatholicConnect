import { useMemo, useState } from 'react'
import { CalendarDays, Info, Save, X } from '@app/components/icons/fontAwesome'
import type { AppIconComponent } from '@app/components/icons/fontAwesome'
import { zodResolver } from '@hookform/resolvers/zod'
import { useForm, type FieldErrors } from 'react-hook-form'
import { Navigate, useLocation, useNavigate } from 'react-router-dom'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { notify } from '@app/components/feedback'
import { Form, FormActions, FormGrid, FormRequiredNote, FormSection, FormSelect, FormSpan, FormTextField, FormTextarea } from '@app/components/formControls'
import { PageHeader, Show, Stack } from '@app/components/layout'
import { Alert, Button, Icon, PageSpinner, Tabs } from '@app/components/ui'
import { useFeatureAccess } from '@app/hooks/useFeatureAccess'
import { collectFieldErrorMessages } from '@app/utilities/formErrors'
import { useCreateProgram, useProgram, useUpdateProgram } from '../hooks/usePrograms'
import type { ProgramFormValues, ProgramTabKey } from '../types/Program.types'
import {
  PROGRAM_STATUS_OPTIONS, PROGRAM_TABS, emptyProgram, programIdFromState, programTabTarget, toProgramFormValues, toProgramInput, toProgramUpdateInput,
} from '../utils/programUtils'
import { PROGRAM_FIELD_LIMITS, programSchema } from '../validators/Program.validator'

const PAGE_TITLE = 'Program Details'

/** The icon of each tab of an edited program (F-25). */
const TAB_ICONS: Readonly<Record<ProgramTabKey, AppIconComponent>> = { details: Info, activities: CalendarDays }

/**
 * Add (`/add-program`) and edit (`/edit-program`, the id in `location.state`) a program of the signed-in user's parish (legacy "Add Program Details"): the
 * name, the establishment date, the status, vision, mission and description, saved as one JSON body. An edited program shows the tabs Details and Activities
 * (owner request 2026-12-22; Activities is the route `/parent-activities`). Cancel and a saved form return to the list.
 */
export default function ProgramFormPage() {
  //#region Hooks
  const navigate = useNavigate()
  const location = useLocation()
  const access = useFeatureAccess('/programs')
  const isEdit = location.pathname === '/edit-program'
  const id = isEdit ? programIdFromState(location.state) : undefined
  const existing = useProgram(id)
  const create = useCreateProgram()
  const update = useUpdateProgram()
  //#endregion

  //#region States
  const [formError, setFormError] = useState<string>()
  //#endregion

  //#region Form
  const values = useMemo(() => (existing.data ? toProgramFormValues(existing.data) : undefined), [existing.data])
  const { control, handleSubmit, formState: { isSubmitting, isDirty } } = useForm<ProgramFormValues>({
    resolver: zodResolver(programSchema),
    defaultValues: emptyProgram(),
    values,
  })
  //#endregion

  //#region Functions
  const goToList = () => { void navigate('/programs') }
  //#endregion

  //#region Handlers
  const handleValid = async (v: ProgramFormValues) => {
    setFormError(undefined)
    try {
      notify.result(PAGE_TITLE, id === undefined ? await create.mutateAsync(toProgramInput(v)) : await update.mutateAsync(toProgramUpdateInput(id, v)))
      goToList()
    } catch (e) {
      setFormError(errorMessage(e))
    }
  }

  const handleInvalid = (errors: FieldErrors<ProgramFormValues>) => {
    notify.error(PAGE_TITLE, collectFieldErrorMessages(errors))
  }

  const openTab = (key: ProgramTabKey) => {
    if (id === undefined || key === 'details') return
    const target = programTabTarget(id, key)
    void navigate(target.path, { state: target.state })
  }
  //#endregion

  //#region Render
  if (isEdit && id === undefined) return <Navigate to="/programs" replace />
  if (isEdit && existing.isLoading) return <PageSpinner />
  if (isEdit && (existing.error || !existing.data)) return <Alert tone="danger" title={PAGE_TITLE}>{errorMessage(existing.error)}</Alert>

  return (
    <Stack gap={6}>
      <PageHeader id="txtPageTitle" title={PAGE_TITLE} />
      <Show when={isEdit}>
        <Tabs id="tabsProgram" items={PROGRAM_TABS.map((tab) => ({ ...tab, icon: <Icon as={TAB_ICONS[tab.key]} /> }))} value="details" onChange={openTab} />
      </Show>
      <Form id="formProgram" onSubmit={(e) => { void handleSubmit(handleValid, handleInvalid)(e) }} error={formError} errorTitle={PAGE_TITLE} dirty={isDirty} submitting={isSubmitting} readOnly={!access.canWrite}>
        <FormRequiredNote id="txtRequiredNote" />
        <FormSection id="sectionBasicInformation" title="Basic Information">
          <FormGrid>
            <FormTextField control={control} id="txtProgramName" name="name" label="Name" required autoFocus placeholder="Enter name" maxLength={PROGRAM_FIELD_LIMITS.name} />
            <FormTextField control={control} id="dtpEstablishmentDate" name="establishedOn" label="Establishment Date" type="date" required placeholder="Select establishment date" />
            <FormSelect control={control} id="ddlProgramStatus" name="status" label="Status" required clearable={false} placeholder="Select status" options={[...PROGRAM_STATUS_OPTIONS]} />
            <FormSpan>
              <FormTextarea control={control} id="txtaVision" name="vision" label="Vision" placeholder="Enter vision" rows={3} maxLength={PROGRAM_FIELD_LIMITS.text} />
            </FormSpan>
            <FormSpan>
              <FormTextarea control={control} id="txtaMission" name="mission" label="Mission" placeholder="Enter mission" rows={3} maxLength={PROGRAM_FIELD_LIMITS.text} />
            </FormSpan>
            <FormSpan>
              <FormTextarea control={control} id="txtaDescription" name="description" label="Description" placeholder="Enter description" rows={3} maxLength={PROGRAM_FIELD_LIMITS.text} />
            </FormSpan>
          </FormGrid>
        </FormSection>

        <FormActions>
          <Show when={access.canWrite}>
            <Button startIcon={<Icon as={Save} />} id="btnSaveProgram" type="submit" variant="primary" loading={isSubmitting}>Save</Button>
          </Show>
          <Button startIcon={<Icon as={X} />} id="btnCancelProgram" variant="outline" onClick={goToList} disabled={isSubmitting}>Cancel</Button>
        </FormActions>
      </Form>
    </Stack>
  )
  //#endregion
}
