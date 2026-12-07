import { useCallback, useEffect, useMemo, useState } from 'react'
import { Save, X } from '@app/components/icons/fontAwesome'
import { zodResolver } from '@hookform/resolvers/zod'
import { useForm, useWatch, type FieldErrors } from 'react-hook-form'
import { useLocation } from 'react-router-dom'
import type { ColumnDef } from '@tanstack/react-table'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { DataTable } from '@app/components/dataTable'
import { notify } from '@app/components/feedback'
import { Form, FormActions, FormRequiredNote, FormSection, RadioGroup, Select, toDropdownOptions, type Option } from '@app/components/formControls'
import { FilterBar, PageHeader, Show, Stack, Text } from '@app/components/layout'
import { Alert, Button, ConfirmDialog, Icon } from '@app/components/ui'
import { useClearStaleValue } from '@app/hooks/useClearStaleValue'
import { useFeatureAccess } from '@app/hooks/useFeatureAccess'
import { useSession } from '@app/stores/sessionStore'
import { collectFieldErrorMessages } from '@app/utilities/formErrors'
import { idToText } from '@app/utilities/valueConvert'
import { useRightRoles, useRights, useSaveRights } from '../hooks/useUserRights'
import type { UserRightFormValues, UserRightRow } from '../types/UserRight.types'
import {
  USER_RIGHTS_PATH, USER_RIGHT_GRID_PAGE_SIZE, USER_RIGHT_PORTAL_OPTIONS, accessGroupName, accessOptions, accessText, applyAccess, changedRights, commitChanges, discardChanges,
  hasLockedRow, isCommonPortal, commonPortalNoun, textToAccess, toRightsQuery, toRolesQuery, toRows, toSaveInput, userRightsFromState,
} from '../utils/userRightUtils'
import { userRightSchema } from '../validators/UserRight.validator'

const PAGE_TITLE = 'User Rights'

/**
 * User Rights (legacy `/user-rights`): choose the portal (Acutis, Diocese or Parish) and the role, then set Read/Write, Read Only or Deny for every page of the portal menu. The Diocese and
 * Parish portals are common places (owner decision 2026-12-01): a role added in the Acutis system is a system role for every diocese and parish, so no diocese or parish is chosen and a save
 * applies to all of them (a diocese or parish cannot change a system role in its own portal). Choosing a value on a group row sets it on the pages under it (a UI helper only). A save sends the
 * changed pages in one transaction and the grid is read again afterwards. The User Rights row of the signed-in user's own role and of the Acutis Admin role (Acutis portal), and of the Admin
 * role (Parish portal), cannot be lowered (the API refuses it too). A page that opens this one for a role (the "User Rights" action of Data Acquisition) passes
 * `{ portalId, roleId }` in `location.state`, and the page starts on that portal and role.
 */
export default function UserRightPage() {
  //#region Hooks
  const location = useLocation()
  const access = useFeatureAccess(USER_RIGHTS_PATH)
  const ownRoleId = useSession((state) => state.user?.roleId)
  const save = useSaveRights()
  //#endregion

  //#region States
  const [formError, setFormError] = useState<string>()
  /** A selector change waiting for the person to confirm that the unsaved grid edits are dropped. */
  const [pendingChange, setPendingChange] = useState<(() => void) | null>(null)
  //#endregion

  //#region Form
  const schema = useMemo(() => userRightSchema(), [])
  const { control, handleSubmit, getValues, setValue } = useForm<UserRightFormValues>({ resolver: zodResolver(schema), defaultValues: userRightsFromState(location.state) })
  const [portalId, roleId, rights] = useWatch({ control, name: ['portalId', 'roleId', 'rights'] })
  //#endregion

  //#region Functions
  const roles = useRightRoles(toRolesQuery(portalId), true)
  const rolesReady = roles.data !== undefined && !roles.isPlaceholderData
  const roleIsStale = rolesReady && !(roles.data ?? []).some((role) => idToText(role.id) === roleId)
  const tree = useRights(toRightsQuery(portalId, roleId), rolesReady && roleId !== '' && !roleIsStale)
  const roleChoices = useMemo<Option[]>(() => (roles.data ?? []).map((role) => ({ value: idToText(role.id), label: role.name })), [roles.data])
  const clearRole = useCallback(() => { setValue('roleId', '') }, [setValue])
  const isEmpty = rights.length === 0
  const hasChanges = useMemo(() => changedRights(rights).length > 0, [rights])
  const canSave = access.canWrite && hasChanges
  const commonPortal = isCommonPortal(portalId)
  const noun = commonPortalNoun(portalId)
  //#endregion

  //#region Effects
  // A chosen role that the portal no longer lists is cleared; nothing is judged while the list loads.
  useClearStaleValue(roleIsStale, roleId !== '', clearRole)

  // The grid follows the tree the API sent (a new role, a new portal, or the read after a save); no tree means no rows.
  useEffect(() => {
    setValue('rights', tree.data ? toRows(tree.data, ownRoleId) : [])
  }, [tree.data, ownRoleId, setValue])
  //#endregion

  //#region Handlers
  /** Runs a selector change at once, or after a confirmation when the grid holds unsaved edits (a new portal or role replaces the grid). */
  const confirmDiscard = (apply: () => void) => {
    if (hasChanges) setPendingChange(() => apply)
    else apply()
  }

  const handleConfirmDiscard = () => {
    pendingChange?.()
    setPendingChange(null)
  }

  const selectPortal = (value: string | null) => {
    setValue('portalId', value ?? getValues('portalId'))
    setValue('roleId', '')
    setFormError(undefined)
  }

  const selectRole = (value: string | null) => {
    setValue('roleId', value ?? '')
    setFormError(undefined)
  }

  const changeAccess = useCallback((featureId: number, value: string) => {
    const choice = textToAccess(value)
    if (choice !== undefined) setValue('rights', applyAccess(getValues('rights'), featureId, choice))
  }, [getValues, setValue])

  const cancel = () => {
    setValue('rights', discardChanges(getValues('rights')))
    setFormError(undefined)
  }

  const handleValid = async (values: UserRightFormValues) => {
    setFormError(undefined)
    try {
      notify.result(PAGE_TITLE, await save.mutateAsync(toSaveInput(values)))
      setValue('rights', commitChanges(getValues('rights')))
    } catch (e) {
      setFormError(errorMessage(e))
    }
  }

  const handleInvalid = (errors: FieldErrors<UserRightFormValues>) => {
    notify.error(PAGE_TITLE, collectFieldErrorMessages(errors))
  }

  const submit = handleSubmit(handleValid, handleInvalid)
  //#endregion

  //#region Columns
  const columns = useMemo<ColumnDef<UserRightRow>[]>(() => [
    {
      id: 'category',
      header: 'Category',
      enableSorting: false,
      accessorFn: (row) => row.category,
      cell: ({ row }) => (row.original.kind === 0 ? <Text weight="semibold">{row.original.category}</Text> : row.original.category),
    },
    { id: 'mainMenu', header: 'Main Menu', enableSorting: false, accessorFn: (row) => row.mainMenu },
    { id: 'subMenu', header: 'Sub-Menu', enableSorting: false, accessorFn: (row) => row.subMenu },
    {
      id: 'access',
      header: 'Access',
      enableSorting: false,
      cell: ({ row }) =>
        row.original.kind === 0 ? null : (
          <RadioGroup
            name={accessGroupName(row.original)}
            label={`Access Of ${row.original.title}`}
            hideLabel
            direction="horizontal"
            disabled={row.original.locked || !access.canWrite}
            options={toDropdownOptions(accessOptions(row.original, access.canWrite))}
            value={accessText(row.original) ?? undefined}
            onValueChange={(value) => { changeAccess(row.original.featureId, value) }}
          />
        ),
    },
  ], [access.canWrite, changeAccess])
  //#endregion

  //#region Render
  const treeError = tree.error ?? roles.error
  return (
    <Stack gap={6}>
      <PageHeader id="txtPageTitle" title={PAGE_TITLE} />
      <Form id="formUserRights" onSubmit={(e) => { void submit(e) }} error={formError} errorTitle={PAGE_TITLE}>
        <FormRequiredNote id="txtRequiredNote" />
        <FormSection id="sectionAccessRights" title="Access Rights">
          <Show when={commonPortal}>
            <Alert tone="info" title="System Roles">
              {`A role added in the Acutis system is a system role for every ${noun}. The rights you save here apply to all of them, and a ${noun} cannot change them in its own portal. A ${noun} can add its own roles and give them rights there.`}
            </Alert>
          </Show>
          <FilterBar>
            <Select id="ddlPortal" label="Portal" required clearable={false} searchable={false} placeholder="Select portal" options={[...USER_RIGHT_PORTAL_OPTIONS]} value={portalId} onChange={(value) => { confirmDiscard(() => { selectPortal(value) }) }} />
            <Select id="ddlRole" label="Role" required placeholder="Select role" options={roleChoices} value={roleId} loading={roles.isFetching} onChange={(value) => { confirmDiscard(() => { selectRole(value) }) }} />
          </FilterBar>
          <Show when={treeError}>
            <Alert tone="danger" title={PAGE_TITLE}>{errorMessage(treeError)}</Alert>
          </Show>
          <DataTable
            id="tblUserRights"
            embedded
            columns={columns}
            data={rights}
            getRowId={(row) => idToText(row.featureId)}
            loading={tree.isFetching}
            searchable={false}
            columnMenu={false}
            initialPageSize={USER_RIGHT_GRID_PAGE_SIZE}
            emptyTitle="No Data Available"
            emptyDescription="Choose a portal and a role to see its access rights."
          />
          <Show when={hasLockedRow(rights)}>
            <Text id="txtLockedNote" size="xs" tone="muted">A role that must keep Read/Write access to User Rights (your own role, or the Admin role) cannot be lowered, so that row cannot be changed.</Text>
          </Show>
        </FormSection>
        <FormActions>
          <Show when={access.canWrite}>
            <Button startIcon={<Icon as={Save} />} id="btnSaveUserRights" type="submit" variant="primary" loading={save.isPending} disabled={!canSave}>Save</Button>
          </Show>
          <Button startIcon={<Icon as={X} />} id="btnCancelUserRights" variant="outline" onClick={cancel} disabled={isEmpty || save.isPending}>Cancel</Button>
        </FormActions>
      </Form>
      <ConfirmDialog
        id="dlgDiscardRights"
        open={pendingChange !== null}
        title="Discard Changes?"
        message="The changes you made to the rights are not saved. Changing the selection will discard them."
        confirmLabel="Discard"
        answers="labels"
        tone="warning"
        onConfirm={handleConfirmDiscard}
        onCancel={() => { setPendingChange(null) }}
      />
    </Stack>
  )
  //#endregion
}
