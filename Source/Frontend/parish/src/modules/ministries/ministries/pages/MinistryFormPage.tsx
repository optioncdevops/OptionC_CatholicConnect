import { useMemo, useState } from 'react'
import { CalendarDays, Info, NotebookPen, Save, X } from '@app/components/icons/fontAwesome'
import type { AppIconComponent } from '@app/components/icons/fontAwesome'
import { zodResolver } from '@hookform/resolvers/zod'
import { useForm, type FieldErrors } from 'react-hook-form'
import { Navigate, useLocation, useNavigate } from 'react-router-dom'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { notify } from '@app/components/feedback'
import { Form, FormActions, FormGrid, FormRequiredNote, FormSection, FormSpan, FormSwitch, FormTextField, FormTextarea } from '@app/components/formControls'
import { PageHeader, Show, Stack } from '@app/components/layout'
import { Alert, Button, Icon, PageSpinner, Tabs } from '@app/components/ui'
import { useFeatureAccess } from '@app/hooks/useFeatureAccess'
import { isoDatePart, todayIsoDate } from '@app/utilities/dateFormat'
import { collectFieldErrorMessages } from '@app/utilities/formErrors'
import { useCreateMinistry, useMinistry, useUpdateMinistry } from '../hooks/useMinistries'
import type { MinistryFormValues, MinistryKind, MinistryTabKey } from '../types/Ministry.types'
import {
  GROUPS_EDIT_PATH, GROUPS_PATH, MINISTRY_KINDS, MINISTRY_TABS, emptyMinistry, groupsEditFromState, ministryIdFromState, ministryKindFromPath, ministryTabTarget,
  toMinistryFormValues, toMinistryInput, toMinistryUpdateInput,
} from '../utils/ministryUtils'
import { MINISTRY_FIELD_LIMITS, ministrySchema } from '../validators/Ministry.validator'
import { MinistryMembersCard } from './partials/MinistryMembersCard'

/** The icon of each tab of an edited ministry (F-25). */
const TAB_ICONS: Readonly<Record<MinistryTabKey, AppIconComponent>> = { details: Info, meetings: NotebookPen, activities: CalendarDays }

/**
 * Add (`/add-council`, ...) and edit (`/edit-council`, ..., the id in `location.state`) one ministry of the page's kind; `/edit-my-ministry` is the edit an
 * office bearer opens from Groups (P64: the id and the API kind number in `location.state`; the API checks the office bearer).
 */
export default function MinistryFormPage() {
  const { pathname, state } = useLocation()
  if (pathname === GROUPS_EDIT_PATH) {
    const target = groupsEditFromState(state)
    if (!target) return <Navigate to={GROUPS_PATH} replace />
    return <MinistryForm key={`groups-${String(target.id)}`} kind={target.kind} id={target.id} viaGroups />
  }
  const kind = ministryKindFromPath(pathname)
  const isEdit = pathname === MINISTRY_KINDS[kind].editPath
  const id = isEdit ? ministryIdFromState(state) : undefined
  if (isEdit && id === undefined) return <Navigate to={MINISTRY_KINDS[kind].listPath} replace />
  return <MinistryForm key={`${pathname}-${String(id ?? 0)}`} kind={kind} id={id} />
}

/**
 * The ministry form (legacy "Add/Edit Council", "... Group And Association", "... Community"): the name, the establishment date, the status and the vision,
 * mission and description, saved as one JSON body; on an edit the Members card holds the members, each saved on its own and read only while the stored
 * ministry is inactive (the server refuses the change too). Cancel and a saved form return to the list. From Groups (`viaGroups`) an office bearer edits
 * through the Groups actions without the page right (the API checks the office bearer) and returns to Groups.
 */
function MinistryForm({ kind, id, viaGroups = false }: { kind: MinistryKind; id: number | undefined; viaGroups?: boolean }) {
  //#region Hooks
  const navigate = useNavigate()
  const config = MINISTRY_KINDS[kind]
  const isEdit = id !== undefined
  const access = useFeatureAccess(config.listPath)
  const existing = useMinistry(kind, id, viaGroups)
  const create = useCreateMinistry(kind)
  const update = useUpdateMinistry(kind, viaGroups)
  const canWrite = viaGroups || access.canWrite
  //#endregion

  //#region States
  const [formError, setFormError] = useState<string>()
  //#endregion

  //#region Form
  const values = useMemo(() => (existing.data ? toMinistryFormValues(existing.data) : undefined), [existing.data])
  const { control, handleSubmit, formState: { isSubmitting, isDirty } } = useForm<MinistryFormValues>({
    resolver: zodResolver(ministrySchema),
    defaultValues: emptyMinistry(),
    values,
  })
  //#endregion

  //#region Functions
  const today = todayIsoDate()
  const goToList = () => { void navigate(viaGroups ? GROUPS_PATH : config.listPath) }
  const openTab = (key: MinistryTabKey) => {
    if (id === undefined || key === 'details') return
    const target = ministryTabTarget(kind, id, key)
    void navigate(target.path, { state: target.state })
  }
  //#endregion

  //#region Handlers
  const handleValid = async (v: MinistryFormValues) => {
    setFormError(undefined)
    try {
      notify.result(config.formTitle, id === undefined ? await create.mutateAsync(toMinistryInput(v)) : await update.mutateAsync(toMinistryUpdateInput(id, v)))
      goToList()
    } catch (e) {
      setFormError(errorMessage(e))
    }
  }

  const handleInvalid = (errors: FieldErrors<MinistryFormValues>) => {
    notify.error(config.formTitle, collectFieldErrorMessages(errors))
  }
  //#endregion

  //#region Render
  if (isEdit && existing.isLoading) return <PageSpinner />
  if (isEdit && (existing.error || !existing.data)) return <Alert tone="danger" title={config.formTitle}>{errorMessage(existing.error)}</Alert>

  return (
    <Stack gap={6}>
      <PageHeader id="txtPageTitle" title={config.formTitle} />
      <Show when={isEdit && !viaGroups}>
        <Tabs id="tabsMinistry" items={MINISTRY_TABS.map((tab) => ({ ...tab, icon: <Icon as={TAB_ICONS[tab.key]} /> }))} value="details" onChange={openTab} />
      </Show>
      <Form id={`form${config.idPart}`} onSubmit={(e) => { void handleSubmit(handleValid, handleInvalid)(e) }} error={formError} errorTitle={config.formTitle} dirty={isDirty} submitting={isSubmitting} readOnly={!access.canWrite}>
        <FormRequiredNote id="txtRequiredNote" />
        <FormSection id="sectionBasicInformation" title="Basic Information">
          <FormGrid>
            <FormTextField control={control} id={`txt${config.idPart}Name`} name="name" label={`${config.singular} Name`} required autoFocus placeholder="Enter name" maxLength={MINISTRY_FIELD_LIMITS.name} />
            <FormTextField control={control} id="dtpEstablishmentDate" name="establishedOn" label="Establishment Date" type="date" required placeholder="Select establishment date" max={today} />
            <FormSwitch fieldAligned control={control} id={`chk${config.idPart}Active`} name="isActive" label="Active" description="The members of an inactive one cannot be changed." />
            <FormSpan>
              <FormTextarea control={control} id="txtaVision" name="vision" label="Vision" placeholder="Enter vision" rows={3} maxLength={MINISTRY_FIELD_LIMITS.text} />
            </FormSpan>
            <FormSpan>
              <FormTextarea control={control} id="txtaMission" name="mission" label="Mission" placeholder="Enter mission" rows={3} maxLength={MINISTRY_FIELD_LIMITS.text} />
            </FormSpan>
            <FormSpan>
              <FormTextarea control={control} id="txtaDescription" name="description" label="Description" placeholder="Enter description" rows={3} maxLength={MINISTRY_FIELD_LIMITS.text} />
            </FormSpan>
          </FormGrid>
        </FormSection>

        <FormActions variant="inline">
          <Show when={canWrite}>
            <Button startIcon={<Icon as={Save} />} id={`btnSave${config.idPart}`} type="submit" variant="primary" loading={isSubmitting}>Save</Button>
          </Show>
          <Button startIcon={<Icon as={X} />} id={`btnCancel${config.idPart}`} variant="outline" onClick={goToList} disabled={isSubmitting}>Cancel</Button>
        </FormActions>
      </Form>
      <Show when={id !== undefined && existing.data}>
        <FormSection
          id="sectionMembers"
          title={`${config.singular} Members`}
          description={existing.data?.isActive === false ? 'This one is inactive, so its members are read only.' : undefined}
        >
          <MinistryMembersCard
            kind={kind}
            ministryId={id ?? 0}
            establishedOn={isoDatePart(existing.data?.establishedOn)}
            canWrite={canWrite && existing.data?.isActive === true}
            viaGroups={viaGroups}
            pageTitle={config.formTitle}
          />
        </FormSection>
      </Show>
    </Stack>
  )
  //#endregion
}
