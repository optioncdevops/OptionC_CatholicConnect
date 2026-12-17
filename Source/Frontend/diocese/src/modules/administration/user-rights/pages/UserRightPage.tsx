import { useCallback, useEffect, useMemo, useState } from 'react'
import { Save, X } from '@app/components/icons/fontAwesome'
import { zodResolver } from '@hookform/resolvers/zod'
import { useForm, useWatch, type FieldErrors } from 'react-hook-form'
import type { ColumnDef } from '@tanstack/react-table'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { DataTable } from '@app/components/dataTable'
import { notify } from '@app/components/feedback'
import { Form, FormActions, FormRequiredNote, FormSection, RadioGroup, Select, toDropdownOptions } from '@app/components/formControls'
import { FilterBar, PageHeader, Show, Stack, Text } from '@app/components/layout'
import { Alert, Button, ConfirmDialog, Icon } from '@app/components/ui'
import { useClearStaleValue } from '@app/hooks/useClearStaleValue'
import { useFeatureAccess } from '@app/hooks/useFeatureAccess'
import { useUnsavedChangesGuard } from '@app/hooks/useUnsavedChangesGuard'
import { useSession } from '@app/stores/sessionStore'
import { collectFieldErrorMessages } from '@app/utilities/formErrors'
import { idToText } from '@app/utilities/valueConvert'
import { useRightRoles, useRights, useSaveRights } from '../hooks/useUserRights'
import type { UserRightFormValues, UserRightRow } from '../types/UserRight.types'
import {
  USER_RIGHTS_PATH, USER_RIGHT_GRID_PAGE_SIZE, accessGroupId, accessOptions, accessText, applyAccess, commitChanges, discardChanges, emptyUserRights,
  changedRights, filterRightRows, hasLockedRow, rightCategoryOptions, rightMainMenuOptions, textToAccess, toRightsQuery, toRoleOptions, toRows, toSaveInput,
} from '../utils/userRightUtils'
import { userRightSchema } from '../validators/UserRight.validator'

const PAGE_TITLE = 'User Rights'

/**
 * User Rights (legacy `/user-rights`): choose the role, then set Read/Write, Read Only or Deny for every page of the Diocese menu in the signed-in
 * user's diocese. Choosing a value on a group row sets it on the pages under it (a UI helper only). A save sends the changed pages in one
 * transaction and the grid is read again afterwards; Save is enabled only once something changed and Cancel asks before it drops the changes.
 * The Role select lists the diocese's own roles first; a system role (the Admin role among them) is shown read only. The User Rights row of a
 * role the signed-in user holds cannot be lowered (the API refuses it too). The grid can be narrowed by Category, Main Menu and a search text
 * (in the browser: the tree is bounded). A page with no row of the diocese is Deny.
 */
export default function UserRightPage() {
  //#region Hooks
  const access = useFeatureAccess(USER_RIGHTS_PATH)
  const ownRoles = useSession((state) => state.roles)
  const save = useSaveRights()
  //#endregion

  //#region States
  const [formError, setFormError] = useState<string>()
  const [pendingRole, setPendingRole] = useState<string | null>(null)
  const [confirmCancel, setConfirmCancel] = useState(false)
  const [category, setCategory] = useState('')
  const [mainMenuId, setMainMenuId] = useState('')
  //#endregion

  //#region Form
  const schema = useMemo(() => userRightSchema(), [])
  const { control, handleSubmit, getValues, setValue } = useForm<UserRightFormValues>({ resolver: zodResolver(schema), defaultValues: emptyUserRights() })
  const [roleId, rights] = useWatch({ control, name: ['roleId', 'rights'] })
  //#endregion

  //#region Functions
  const roles = useRightRoles()
  const rolesReady = roles.data !== undefined
  const roleIsStale = rolesReady && roleId !== '' && !(roles.data ?? []).some((role) => idToText(role.id) === roleId)
  const tree = useRights(toRightsQuery(roleId), rolesReady && roleId !== '' && !roleIsStale)
  const ownRoleIds = useMemo(() => ownRoles.map((role) => role.roleId), [ownRoles])
  const roleChoices = useMemo(() => toRoleOptions(roles.data ?? []), [roles.data])
  const categoryChoices = useMemo(() => rightCategoryOptions(rights), [rights])
  const mainMenuChoices = useMemo(() => rightMainMenuOptions(rights, category), [rights, category])
  const visibleRows = useMemo(() => filterRightRows(rights, category, mainMenuId), [rights, category, mainMenuId])
  // A system role (added in the Acutis system for every diocese) is shown read only: only the Acutis administrator changes its rights.
  const isSystemRole = (roles.data ?? []).some((role) => idToText(role.id) === roleId && role.isSystem)
  const clearRole = useCallback(() => { setValue('roleId', '') }, [setValue])
  const isEmpty = rights.length === 0
  const canChange = access.canWrite && !isSystemRole
  const isDirty = changedRights(rights).length > 0
  const canSave = canChange && !isEmpty && isDirty
  const guard = useUnsavedChangesGuard({ dirty: isDirty, submitting: save.isPending })
  //#endregion

  //#region Effects
  // A chosen role that the diocese no longer lists is cleared; nothing is judged while the list loads.
  useClearStaleValue(roleIsStale, roleId !== '', clearRole)

  // The grid follows the tree the API sent (a new role, or the read after a save); no tree means no rows.
  useEffect(() => {
    setValue('rights', tree.data ? toRows(tree.data, ownRoleIds) : [])
  }, [tree.data, ownRoleIds, setValue])
  //#endregion

  //#region Handlers
  const applyRole = (value: string | null) => {
    setValue('roleId', value ?? '')
    setFormError(undefined)
  }

  // Switching the role drops the unsaved choices of the current one, so a dirty grid asks first.
  const selectRole = (value: string | null) => {
    if (isDirty && (value ?? '') !== roleId) setPendingRole(value ?? '')
    else applyRole(value)
  }

  const confirmSwitchRole = () => {
    applyRole(pendingRole)
    setPendingRole(null)
  }

  const changeAccess = useCallback((featureId: number, value: string) => {
    const choice = textToAccess(value)
    if (!canChange) return
    if (choice !== undefined) setValue('rights', applyAccess(getValues('rights'), featureId, choice))
  }, [canChange, getValues, setValue])

  const discard = () => {
    setValue('rights', discardChanges(getValues('rights')))
    setFormError(undefined)
    setConfirmCancel(false)
  }

  // Cancel drops every unsaved choice of the role, so a dirty grid asks first.
  const cancel = () => {
    if (isDirty) setConfirmCancel(true)
    else discard()
  }

  const selectCategory = (value: string | null) => {
    setCategory(value ?? '')
    setMainMenuId('')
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
            name={accessGroupId(row.original)}
            label={`Access Of ${row.original.title}`}
            hideLabel
            direction="horizontal"
            disabled={row.original.locked || !access.canWrite || isSystemRole}
            options={toDropdownOptions(accessOptions(row.original, access.canWrite && !isSystemRole))}
            value={accessText(row.original) ?? undefined}
            onValueChange={(value) => { changeAccess(row.original.featureId, value) }}
          />
        ),
    },
  ], [access.canWrite, isSystemRole, changeAccess])
  //#endregion

  //#region Render
  const treeError = tree.error ?? roles.error
  return (
    <Stack gap={6}>
      <PageHeader id="txtPageTitle" title={PAGE_TITLE} />
      <Form id="formUserRights" onSubmit={(e) => { void submit(e) }} error={formError} errorTitle={PAGE_TITLE} readOnly={!access.canWrite}>
        <FormRequiredNote id="txtRequiredNote" />
        <FormSection id="sectionAccessRights" title="Access Rights" description="Choosing an access on a main menu or page row also sets it on every sub-page under it.">
        <Show when={isSystemRole}>
          <Alert tone="info" title="System Role">This Role Is Common To Every Diocese. Its Access Rights Are Set In The Acutis Portal And Cannot Be Changed Here. You Can Add Your Own Roles And Give Them Rights.</Alert>
        </Show>
        <FilterBar>
          <Select id="ddlRole" label="Role" required placeholder="Select role" options={roleChoices} value={roleId} loading={roles.isFetching} onChange={selectRole} />
        </FilterBar>
        <Show when={treeError}>
          <Alert tone="danger" title={PAGE_TITLE}>{errorMessage(treeError)}</Alert>
        </Show>
        <DataTable
          id="tblUserRights"
          embedded
          columns={columns}
          data={visibleRows}
          getRowId={(row) => idToText(row.featureId)}
          loading={tree.isFetching}
          searchable
          filters={
            <>
              <Select id="filterRightCategory" label="Category" placeholder="All" options={categoryChoices} value={category} onChange={selectCategory} disabled={isEmpty} />
              <Select id="filterRightMainMenu" label="Main Menu" placeholder="All" options={mainMenuChoices} value={mainMenuId} onChange={(value) => { setMainMenuId(value ?? '') }} disabled={isEmpty} />
            </>
          }
          columnMenu={false}
          initialPageSize={USER_RIGHT_GRID_PAGE_SIZE}
          emptyTitle="No Data Available"
          emptyDescription="Choose a role to see its access rights."
        />
        <Show when={hasLockedRow(rights)}>
          <Alert id="txtLockedNote" tone="info">A role you hold must keep Read/Write access to User Rights, so that row cannot be changed.</Alert>
        </Show>
        </FormSection>
        <FormActions>
          <Button startIcon={<Icon as={Save} />} id="btnSaveUserRights" type="submit" variant="primary" loading={save.isPending} disabled={!canSave}>Save</Button>
          <Button startIcon={<Icon as={X} />} id="btnCancelUserRights" variant="outline" onClick={cancel} disabled={isEmpty || !isDirty || save.isPending}>Cancel</Button>
        </FormActions>
      </Form>
      {guard}
      <ConfirmDialog
        id="dlgSwitchRole"
        open={pendingRole !== null}
        title="Switch Role?"
        message="You have changes that are not saved for this role. Switching will discard them."
        confirmLabel="Switch Role"
        tone="warning"
        onConfirm={confirmSwitchRole}
        onCancel={() => { setPendingRole(null) }}
      />
      <ConfirmDialog
        id="dlgDiscardRights"
        open={confirmCancel}
        title="Discard Changes?"
        message="You have changes that are not saved for this role. Cancel will discard them."
        confirmLabel="Discard"
        cancelLabel="Keep Editing"
        answers="labels"
        tone="warning"
        onConfirm={discard}
        onCancel={() => { setConfirmCancel(false) }}
      />
    </Stack>
  )
  //#endregion
}
