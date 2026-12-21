import { useCallback, useMemo, useState } from 'react'
import { Save, X } from '@app/components/icons/fontAwesome'
import { zodResolver } from '@hookform/resolvers/zod'
import type { ColumnDef } from '@tanstack/react-table'
import { useForm, useWatch, type FieldErrors } from 'react-hook-form'
import { Navigate, useLocation, useNavigate } from 'react-router-dom'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { DataTable } from '@app/components/dataTable'
import { notify } from '@app/components/feedback'
import { Form, FormActions, FormGrid, FormMultiSelect, FormRequiredNote, FormRichTextEditor, FormSection, FormSelect, FormSpan, FormTextField } from '@app/components/formControls'
import { PageHeader, Show, Stack } from '@app/components/layout'
import { Alert, Button, Icon, PageSpinner } from '@app/components/ui'
import { useClearStaleValue } from '@app/hooks/useClearStaleValue'
import { useFeatureAccess } from '@app/hooks/useFeatureAccess'
import { formatDate } from '@app/utilities/dateFormat'
import { collectFieldErrorMessages } from '@app/utilities/formErrors'
import { useCluster, useClusterOptions, useSaveCluster } from '../hooks/useClusters'
import type { ClusterClergy, ClusterFormValues } from '../types/Cluster.types'
import { CLUSTER_PATHS, clusterIdFromState, emptyCluster, toFormValues, toInput, toMainParishOptions, toParishOptions, toPastorOptions } from '../utils/clusterUtils'
import { CLUSTER_FIELD_LIMITS, clusterSchema } from '../validators/Cluster.validator'

const ADD_TITLE = 'Add Cluster'
const EDIT_TITLE = 'Edit Cluster'

/**
 * Add (`/add-cluster`) and edit (`/edit-cluster`, the id in `location.state`) a cluster: its Id, name, two or more parishes (only parishes without a parish
 * priest; a parish of another cluster cannot be chosen), the main parish (one of the chosen parishes), the parish priest (a pastor who serves no parish; he becomes
 * the parish priest of every parish of the cluster, script 927, and can sign in to the Parish portal and its Cluster Dashboard) and notes. The edit page also lists the clergy serving the
 * cluster; while other clergy serve it, the main parish stays (the server refuses the change). Other clergy are assigned on the Pastor Transfer page.
 */
export default function ClusterFormPage() {
  //#region Hooks
  const navigate = useNavigate()
  const location = useLocation()
  const isEdit = location.pathname === CLUSTER_PATHS.edit
  const PAGE_TITLE = isEdit ? EDIT_TITLE : ADD_TITLE
  const id = isEdit ? clusterIdFromState(location.state) : undefined
  const access = useFeatureAccess(CLUSTER_PATHS.list)
  const existing = useCluster(id)
  const options = useClusterOptions()
  const save = useSaveCluster(id)
  //#endregion

  //#region States
  const [formError, setFormError] = useState<string>()
  //#endregion

  //#region Form
  // The Id is typed (and required) on an add when the diocese types its ids; the server decides that, so the form follows the same answer.
  const codeRequired = !isEdit && !(options.data?.isAutoCode ?? false)
  const { control, handleSubmit, setValue, formState: { isDirty, isSubmitting } } = useForm<ClusterFormValues>({
    mode: 'onChange',
    resolver: zodResolver(clusterSchema(codeRequired)),
    defaultValues: emptyCluster(),
    values: existing.data ? toFormValues(existing.data) : undefined,
  })
  const [parishIds, mainParishId] = useWatch({ control, name: ['parishIds', 'mainParishId'] })
  //#endregion

  //#region Functions
  const allParishes = options.data?.parishes
  const parishOptions = useMemo(() => toParishOptions(allParishes ?? [], id), [allParishes, id])
  const allPastors = options.data?.pastors
  const pastorOptions = useMemo(() => toPastorOptions(allPastors ?? [], id), [allPastors, id])
  const mainParishOptions = useMemo(() => toMainParishOptions(allParishes ?? [], parishIds), [allParishes, parishIds])
  const mainParishIsStale = !parishIds.includes(mainParishId)
  const clearMainParish = useCallback(() => { setValue('mainParishId', '', { shouldDirty: true }) }, [setValue])
  const clergy = existing.data?.clergy ?? []
  const pastorId = existing.data?.pastorId ?? null
  const mainParishLocked = clergy.some((member) => member.userId !== pastorId)
  const clergyColumns = useMemo<ColumnDef<ClusterClergy>[]>(() => [
    { id: 'name', header: 'Name', accessorKey: 'name' },
    { id: 'roleName', header: 'Role', accessorKey: 'roleName' },
    { id: 'dateFrom', header: 'From', accessorFn: (member) => formatDate(member.dateFrom) },
  ], [])
  //#endregion

  //#region Effects
  // The main parish is one of the chosen parishes: when it is taken out of the Parishes field, it is cleared.
  useClearStaleValue(mainParishIsStale, mainParishId !== '', clearMainParish)
  //#endregion

  //#region Handlers
  const handleValid = async (values: ClusterFormValues) => {
    setFormError(undefined)
    try {
      notify.result(PAGE_TITLE, await save.mutateAsync(toInput(values, !isEdit)))
      void navigate(CLUSTER_PATHS.list)
    } catch (e) {
      setFormError(errorMessage(e))
    }
  }

  const handleInvalid = (errors: FieldErrors<ClusterFormValues>) => {
    notify.error(PAGE_TITLE, collectFieldErrorMessages(errors))
  }

  const submit = handleSubmit(handleValid, handleInvalid)
  //#endregion

  //#region Render
  if (isEdit && id === undefined) return <Navigate to={CLUSTER_PATHS.list} replace />
  if ((isEdit && existing.isLoading) || options.isLoading) return <PageSpinner />
  if (isEdit && existing.error) return <Alert tone="danger" title={PAGE_TITLE}>{errorMessage(existing.error)}</Alert>
  if (options.error) return <Alert tone="danger" title={PAGE_TITLE}>{errorMessage(options.error)}</Alert>
  const isAutoCode = options.data?.isAutoCode ?? false
  const showCode = isEdit || !isAutoCode
  const codeIsFirst = showCode && !isEdit

  return (
    <Stack gap={6}>
      <PageHeader id="txtPageTitle" title={PAGE_TITLE} />
      <Form id="formCluster" onSubmit={(e) => { void submit(e) }} error={formError} errorTitle={PAGE_TITLE} dirty={isDirty} submitting={isSubmitting} readOnly={!access.canWrite}>
        <FormRequiredNote id="txtRequiredNote" />
        <FormSection id="sectionClusterInformation" title="Cluster Information" description={isAutoCode && !isEdit ? 'The Id is generated when the cluster is saved.' : undefined}>
          <FormGrid cols={4}>
            <Show when={showCode}>
              <FormTextField id="txtCode" control={control} name="code" label="Cluster Id" required={!isEdit} disabled={isEdit} autoFocus={codeIsFirst} placeholder="Enter Cluster Id" maxLength={CLUSTER_FIELD_LIMITS.code} />
            </Show>
            <FormTextField id="txtName" control={control} name="name" label="Cluster Name" required autoFocus={!codeIsFirst} placeholder="Enter Cluster Name" maxLength={CLUSTER_FIELD_LIMITS.name} />
            {/* Parishes take two columns, so Id, Name and Parishes fill the first row and Main Parish and Parish Priest sit together on the second. */}
            <FormSpan span={2}>
              <FormMultiSelect id="ddlParishes" control={control} name="parishIds" label="Parishes" required placeholder="Select parishes" hint="Only parishes without a parish priest are listed. A parish can be in one cluster only." options={parishOptions} />
            </FormSpan>
            <FormSelect id="ddlMainParish" control={control} name="mainParishId" label="Main Parish" required placeholder="Select main parish" options={mainParishOptions} disabled={mainParishLocked}
              hint={mainParishLocked ? 'Clergy serve this cluster: transfer them first to change the main parish.' : 'Choose one of the selected parishes.'} />
            <FormSelect id="ddlParishPriest" control={control} name="pastorId" label="Parish Priest" required placeholder="Select parish priest" options={pastorOptions}
              hint="Only pastors who serve no parish are listed. The pastor chosen becomes the parish priest of every selected parish and can sign in to the Parish portal to see the Cluster Dashboard." />
          </FormGrid>
        </FormSection>

        <FormSection id="sectionNotes" title="Notes">
          <FormRichTextEditor id="txtaNotes" control={control} name="notes" label="Notes" placeholder="Enter notes" minHeight={140} maxLength={CLUSTER_FIELD_LIMITS.notes} />
        </FormSection>

        <Show when={isEdit}>
          <FormSection id="sectionClusterClergy" title="Cluster Clergy" description="The parish priest is chosen above; assign other clergy on the Pastor Transfer page with the type Cluster Parish.">
            <DataTable level="secondary" id="tblClusterClergy" columns={clergyColumns} data={clergy} getRowId={(row) => String(row.userId)} searchable={false} columnMenu={false} emptyTitle="No Clergy" emptyDescription="No clergy serve this cluster yet." />
          </FormSection>
        </Show>

        <FormActions>
          <Show when={access.canWrite}>
            <Button startIcon={<Icon as={Save} />} id="btnSaveCluster" type="submit" variant="primary" loading={isSubmitting}>Save</Button>
          </Show>
          <Button startIcon={<Icon as={X} />} id="btnCancelCluster" variant="outline" onClick={() => { void navigate(CLUSTER_PATHS.list) }}>Cancel</Button>
        </FormActions>
      </Form>
    </Stack>
  )
  //#endregion
}
