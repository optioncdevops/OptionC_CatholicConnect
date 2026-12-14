import { useMemo, useState, type ReactNode } from 'react'
import { Save, X } from '@app/components/icons/fontAwesome'
import type { ColumnDef } from '@tanstack/react-table'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { DataTable } from '@app/components/dataTable'
import { notify } from '@app/components/feedback'
import { Form, FormActions, FormSection, RadioGroup } from '@app/components/form'
import { Grid } from '@app/components/layout'
import { Button, Icon } from '@app/components/ui'
import { useRoleRights, useUpdateRoleRights } from '../../hooks/useRoleRights'
import type { RoleRightChanges, RoleRightRow } from '../../types/RoleRight.types'
import { accessOf, accessOptions, toRoleRightInput } from '../../utils/roleRightUtils'
import { roleRightSchema } from '../../validators/RoleRight.validator'

export interface RoleRightGridProps {
  roleId: number
  /** False for a Read Only role: every choice is disabled and there is no Save. */
  canWrite: boolean
  /** The title of the page: the title of every toast and of the error alert (rule F-11). */
  pageTitle: string
  /** The role picker, drawn above the grid inside the same panel. */
  roleSelect: ReactNode
}

/** The grid of one role: every page with its group and a None, Read Only or Read/Write choice, searched by page name on screen; Save sends every page in one call. */
export function RoleRightGrid({ roleId, canWrite, pageTitle, roleSelect }: RoleRightGridProps) {
  //#region Hooks
  const rights = useRoleRights(roleId)
  const update = useUpdateRoleRights()
  //#endregion

  //#region States
  const [changes, setChanges] = useState<RoleRightChanges>({})
  const [formError, setFormError] = useState<string>()
  //#endregion

  //#region Handlers
  const choose = (featureId: number, value: string) => {
    setChanges((current) => ({ ...current, [featureId]: value }))
  }

  const save = async () => {
    setFormError(undefined)
    const input = toRoleRightInput(roleId, rights.data ?? [], changes)
    const checked = roleRightSchema.safeParse(input)
    if (!checked.success) {
      notify.error(pageTitle, checked.error.issues.map((issue) => issue.message).join(' '))
      return
    }
    try {
      notify.result(pageTitle, await update.mutateAsync(input))
      setChanges({})
    } catch (e) {
      setFormError(errorMessage(e))
    }
  }
  //#endregion

  //#region Columns
  const columns = useMemo<ColumnDef<RoleRightRow>[]>(() => [
    { id: 'title', header: 'Page', accessorKey: 'title' },
    { id: 'groupTitle', header: 'Group', accessorKey: 'groupTitle' },
    {
      id: 'access',
      header: 'Access',
      enableSorting: false,
      cell: ({ row }) => (
        <RadioGroup
          inline
          dense
          name={`rdoRoleRightAccess${String(row.original.featureId)}`}
          options={accessOptions(row.original.featureId).map((option) => ({ ...option, disabled: !canWrite }))}
          value={accessOf(row.original, changes)}
          onChange={(value) => { choose(row.original.featureId, value) }}
        />
      ),
    },
  ], [canWrite, changes])
  //#endregion

  //#region Render
  return (
    <Form id="formRoleRight" onSubmit={(e) => { e.preventDefault(); void save() }} dirty={Object.keys(changes).length > 0} submitting={update.isPending} error={formError} errorTitle={pageTitle}>
      <FormSection id="sectionRoleRights">
        <Grid cols={3}>
          {roleSelect}
        </Grid>
        <DataTable
          id="tblRoleRights"
          level="secondary"
          columns={columns}
          data={rights.data ?? []}
          getRowId={(row) => String(row.featureId)}
          loading={rights.isLoading || rights.isFetching}
          error={rights.error ? errorMessage(rights.error) : null}
          onRetry={() => { void rights.refetch() }}
          emptyTitle="No Pages Found"
          initialPageSize={50}
          columnMenu={false}
          hidePrint
        />
      </FormSection>
      <FormActions>
        {canWrite && <Button startIcon={<Icon as={Save} />} id="btnSaveRoleRight" type="submit" variant="primary" loading={update.isPending}>Save</Button>}
        <Button startIcon={<Icon as={X} />} id="btnCancelRoleRight" variant="outline" onClick={() => { setChanges({}); setFormError(undefined) }} disabled={update.isPending}>Cancel</Button>
      </FormActions>
    </Form>
  )
  //#endregion
}
