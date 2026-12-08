import { useCallback, useEffect, useMemo, useState } from 'react'
import { Save, X } from '@app/components/icons/fontAwesome'
import { zodResolver } from '@hookform/resolvers/zod'
import { useForm, useWatch, type FieldErrors } from 'react-hook-form'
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
  USER_RIGHTS_PATH, USER_RIGHT_GRID_PAGE_SIZE, accessGroupName, accessOptions, accessText, applyAccess, commitChanges, discardChanges, emptyUserRights,
  changedRights, hasLockedRow, sourceText, textToAccess, toRightsQuery, toRows, toSaveInput,
} from '../utils/userRightUtils'
import { userRightSchema } from '../validators/UserRight.validator'

const PAGE_TITLE = 'User Rights'

/**
 * User Rights (legacy `/user-rights`): choose the role, then set Read/Write, Read Only or Deny for every page of the Parish menu in the signed-in
 * user's parish. Choosing a value on a group row sets it on the pages under it (a UI helper only). A save sends the changed pages in one
 * transaction and the grid is read again afterwards. The User Rights row of a role the signed-in user holds and of the Admin role cannot be
 * lowered (the API refuses it too). A page whose access is the default of the role (no row of this parish) is marked "Default".
 */
export default function UserRightPage() {
  //#region Hooks
  const access = useFeatureAccess(USER_RIGHTS_PATH)
  const ownRoles = useSession((state) => state.roles)
  const save = useSaveRights()
  //#endregion

  //#region States
  const [formError, setFormError] = useState<string>()
  const [nextRole, setNextRole] = useState<string | null>(null)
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
  const roleChoices = useMemo<Option[]>(() => (roles.data ?? []).map((role) => ({ value: idToText(role.id), label: role.name, description: role.isSystem ? 'System Role' : undefined })), [roles.data])
  // A system role (added in the Acutis system for every parish) is shown read only: only the Acutis administrator changes its rights.
  const isSystemRole = (roles.data ?? []).some((role) => idToText(role.id) === roleId && role.isSystem)
  const clearRole = useCallback(() => { setValue('roleId', '') }, [setValue])
  const isEmpty = rights.length === 0
  const canChange = access.canWrite && !isSystemRole
  const canSave = canChange && !isEmpty
  //#endregion

  //#region Effects
  // A chosen role that the parish no longer lists is cleared; nothing is judged while the list loads.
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

  /** Choosing another role throws the unsaved edits of the grid away, so the person confirms first. */
  const selectRole = (value: string | null) => {
    if (changedRights(rights).length > 0 && (value ?? '') !== roleId) setNextRole(value ?? '')
    else applyRole(value)
  }

  const changeAccess = useCallback((featureId: number, value: string) => {
    const choice = textToAccess(value)
    if (!canChange) return
    if (choice !== undefined) setValue('rights', applyAccess(getValues('rights'), featureId, choice))
  }, [canChange, getValues, setValue])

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
    { id: 'source', header: 'Source', enableSorting: false, accessorFn: (row) => sourceText(row) },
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
      <Form id="formUserRights" onSubmit={(e) => { void submit(e) }} error={formError} errorTitle={PAGE_TITLE}>
        <FormRequiredNote id="txtRequiredNote" />
        <FormSection id="sectionAccessRights" title="Access Rights">
        <Show when={isSystemRole}>
          <Alert tone="info" title="System Role">This Role Is Common To Every Parish. Its Access Rights Are Set In The Acutis Portal And Cannot Be Changed Here. You Can Add Your Own Roles And Give Them Rights.</Alert>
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
          data={rights}
          getRowId={(row) => idToText(row.featureId)}
          loading={tree.isFetching}
          searchable={false}
          columnMenu={false}
          initialPageSize={USER_RIGHT_GRID_PAGE_SIZE}
          emptyTitle="No Data Available"
          emptyDescription="Choose a role to see its access rights."
        />
        <Show when={hasLockedRow(rights)}>
          <Text id="txtLockedNote" size="xs" tone="muted">A role you hold and the Admin role must keep Read/Write access to User Rights, so that row cannot be changed.</Text>
        </Show>
        </FormSection>
        <FormActions>
          <Button startIcon={<Icon as={Save} />} id="btnSaveUserRights" type="submit" variant="primary" loading={save.isPending} disabled={!canSave}>Save</Button>
          <Button startIcon={<Icon as={X} />} id="btnCancelUserRights" variant="outline" onClick={cancel} disabled={isEmpty || save.isPending}>Cancel</Button>
        </FormActions>
      </Form>
      <ConfirmDialog
        id="dlgChangeRole"
        open={nextRole !== null}
        title="Discard Changes"
        message="Are you sure to discard the unsaved access changes of this Role?"
        confirmLabel="Discard"
        tone="warning"
        onConfirm={() => { applyRole(nextRole); setNextRole(null) }}
        onCancel={() => { setNextRole(null) }}
      />
    </Stack>
  )
  //#endregion
}
