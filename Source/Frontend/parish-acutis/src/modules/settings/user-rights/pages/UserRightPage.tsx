import { useCallback, useEffect, useMemo, useState } from 'react'
import { Save, X } from '@app/components/icons/fontAwesome'
import { zodResolver } from '@hookform/resolvers/zod'
import { useForm, useWatch, type FieldErrors } from 'react-hook-form'
import type { ColumnDef } from '@tanstack/react-table'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { DataTable } from '@app/components/dataTable'
import { notify } from '@app/components/feedback'
import { Form, FormActions, FormRequiredNote, RadioGroup, Select, toDropdownOptions, type Option } from '@app/components/formControls'
import { FilterBar, PageHeader, Show, Stack, Text } from '@app/components/layout'
import { Alert, Button, ConfirmDialog, Icon } from '@app/components/ui'
import { appConfig } from '@app/config/app.config'
import { useClearStaleValue } from '@app/hooks/useClearStaleValue'
import { useDebounce } from '@app/hooks/useDebounce'
import { useFeatureAccess } from '@app/hooks/useFeatureAccess'
import { useSession } from '@app/stores/sessionStore'
import { collectFieldErrorMessages } from '@app/utilities/formErrors'
import { idToText } from '@app/utilities/valueConvert'
import { useRightDioceses, useRightParishes, useRightRoles, useRights, useSaveRights } from '../hooks/useUserRights'
import type { UserRightFormValues, UserRightRow } from '../types/UserRight.types'
import {
  USER_RIGHTS_PATH, USER_RIGHT_GRID_PAGE_SIZE, USER_RIGHT_PORTAL_OPTIONS, accessGroupName, accessOptions, accessText, allScopeConfirmText, allScopeNote, applyAccess, canLoadRoles, commitChanges,
  dioceseListHint, dioceseOptions, discardChanges, emptyUserRights, hasLockedRow, isAllScope, isDiocesePortal, isParishPortal, parishListHint, parishOptions, textToAccess, toDioceseQuery,
  toParishQuery, toRightsQuery, toRolesQuery, toRows, toSaveInput, changedRights,
} from '../utils/userRightUtils'
import { USER_RIGHT_LIMITS, userRightSchema } from '../validators/UserRight.validator'

const PAGE_TITLE = 'User Rights'

/**
 * User Rights (legacy `/user-rights`): choose the portal (Acutis, Diocese or Parish), the diocese (Diocese portal) or the parish (Parish portal), each a
 * searchable select bound to the server whose first option is "All Dioceses" / "All Parishes", and the role, then set Read/Write, Read Only or Deny for every page
 * of the portal menu, listed in menu order (each sub-menu under its main menu) on one page. Choosing a value on a group row sets it on the pages under it (a UI
 * helper only). A save sends the changed pages in one transaction (for all dioceses or all parishes after a confirmation) and the grid is read again afterwards.
 * The User Rights row of the signed-in user's own role and of the Acutis Admin role (Acutis portal), and of the Admin role (Parish portal), cannot be lowered
 * (the API refuses it too).
 */
export default function UserRightPage() {
  //#region Hooks
  const access = useFeatureAccess(USER_RIGHTS_PATH)
  const ownRoleId = useSession((state) => state.user?.roleId)
  const save = useSaveRights()
  //#endregion

  //#region States
  const [dioceseSearch, setDioceseSearch] = useState('')
  const [selectedDiocese, setSelectedDiocese] = useState<Option | null>(null)
  const [parishSearch, setParishSearch] = useState('')
  const [selectedParish, setSelectedParish] = useState<Option | null>(null)
  const [formError, setFormError] = useState<string>()
  /** A selector change waiting for the person to confirm that the unsaved grid edits are dropped. */
  const [pendingChange, setPendingChange] = useState<(() => void) | null>(null)
  /** A valid save for all dioceses or all parishes waiting for the person to confirm it. */
  const [pendingSave, setPendingSave] = useState<UserRightFormValues | null>(null)
  //#endregion

  //#region Form
  const schema = useMemo(() => userRightSchema(), [])
  const { control, handleSubmit, getValues, setValue } = useForm<UserRightFormValues>({ resolver: zodResolver(schema), defaultValues: emptyUserRights() })
  const [portalId, dioceseId, parishId, roleId, rights] = useWatch({ control, name: ['portalId', 'dioceseId', 'parishId', 'roleId', 'rights'] })
  //#endregion

  //#region Functions
  const dioceseMode = isDiocesePortal(portalId)
  const debouncedSearch = useDebounce(dioceseSearch, appConfig.searchDebounceMs)
  const dioceses = useRightDioceses(toDioceseQuery(debouncedSearch, USER_RIGHT_LIMITS.dioceseSearch), dioceseMode)
  const parishMode = isParishPortal(portalId)
  const debouncedParishSearch = useDebounce(parishSearch, appConfig.searchDebounceMs)
  const parishes = useRightParishes(toParishQuery(debouncedParishSearch, USER_RIGHT_LIMITS.parishSearch), parishMode)
  const rolesEnabled = canLoadRoles(portalId, dioceseId, parishId)
  const roles = useRightRoles(toRolesQuery(portalId, dioceseId, parishId), rolesEnabled)
  const rolesReady = rolesEnabled && roles.data !== undefined && !roles.isPlaceholderData
  const roleIsStale = rolesReady && !(roles.data ?? []).some((role) => idToText(role.id) === roleId)
  const tree = useRights(toRightsQuery(portalId, dioceseId, parishId, roleId), rolesReady && roleId !== '' && !roleIsStale)
  const dioceseItems = dioceses.data?.items
  const dioceseChoices = useMemo(() => dioceseOptions(dioceseItems ?? [], selectedDiocese), [dioceseItems, selectedDiocese])
  const parishItems = parishes.data?.items
  const parishChoices = useMemo(() => parishOptions(parishItems ?? [], selectedParish), [parishItems, selectedParish])
  const roleChoices = useMemo<Option[]>(() => (roles.data ?? []).map((role) => ({ value: idToText(role.id), label: role.name })), [roles.data])
  const clearRole = useCallback(() => { setValue('roleId', '') }, [setValue])
  const dioceseHint = dioceseListHint(dioceseItems?.length ?? 0, dioceses.data?.totalCount ?? 0)
  const parishHint = parishListHint(parishItems?.length ?? 0, parishes.data?.totalCount ?? 0)
  const allScope = isAllScope(portalId, dioceseId, parishId)
  const scopeNote = allScopeNote(portalId, dioceseId, parishId)
  const confirmText = allScopeConfirmText(portalId)
  const isEmpty = rights.length === 0
  const hasChanges = useMemo(() => changedRights(rights).length > 0, [rights])
  const canSave = access.canWrite && hasChanges
  //#endregion

  //#region Effects
  // A chosen role that the portal (or diocese) no longer lists is cleared; nothing is judged while the list loads.
  useClearStaleValue(roleIsStale, roleId !== '', clearRole)

  // The grid follows the tree the API sent (a new role, a new scope, or the read after a save); no tree means no rows.
  useEffect(() => {
    setValue('rights', tree.data ? toRows(tree.data, ownRoleId) : [])
  }, [tree.data, ownRoleId, setValue])
  //#endregion

  //#region Handlers
  /** Runs a selector change at once, or after a confirmation when the grid holds unsaved edits (a new scope replaces the grid). */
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
    setValue('dioceseId', '')
    setValue('parishId', '')
    setValue('roleId', '')
    setSelectedDiocese(null)
    setSelectedParish(null)
    setDioceseSearch('')
    setParishSearch('')
    setFormError(undefined)
  }

  const selectDiocese = (value: string | null) => {
    setValue('dioceseId', value ?? '')
    if (value === null) setValue('roleId', '')
    setSelectedDiocese(dioceseChoices.find((option) => option.value === value) ?? null)
    setFormError(undefined)
  }

  const selectParish = (value: string | null) => {
    setValue('parishId', value ?? '')
    if (value === null) setValue('roleId', '')
    setSelectedParish(parishChoices.find((option) => option.value === value) ?? null)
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

  const runSave = async (values: UserRightFormValues) => {
    setFormError(undefined)
    try {
      notify.result(PAGE_TITLE, await save.mutateAsync(toSaveInput(values)))
      setValue('rights', commitChanges(getValues('rights')))
    } catch (e) {
      setFormError(errorMessage(e))
    }
  }

  /** A save for all dioceses or all parishes asks first (it changes every one of them); one diocese or parish saves at once. */
  const handleValid = async (values: UserRightFormValues) => {
    if (allScope) setPendingSave(values)
    else await runSave(values)
  }

  const handleConfirmSave = async () => {
    if (pendingSave) await runSave(pendingSave)
    setPendingSave(null)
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
            options={toDropdownOptions(accessOptions(row.original, access.canWrite))}
            value={accessText(row.original) ?? undefined}
            onValueChange={(value) => { changeAccess(row.original.featureId, value) }}
          />
        ),
    },
  ], [access.canWrite, changeAccess])
  //#endregion

  //#region Render
  const treeError = tree.error ?? roles.error ?? dioceses.error ?? parishes.error
  return (
    <Stack gap={6}>
      <PageHeader id="txtPageTitle" title={PAGE_TITLE} />
      <Form id="formUserRights" onSubmit={(e) => { void submit(e) }} error={formError} errorTitle={PAGE_TITLE}>
        <FormRequiredNote id="txtRequiredNote" />
        <FilterBar>
            <Select id="ddlPortal" label="Portal" required clearable={false} searchable={false} placeholder="Select portal" options={[...USER_RIGHT_PORTAL_OPTIONS]} value={portalId} onChange={(value) => { confirmDiscard(() => { selectPortal(value) }) }} />
            <Show when={dioceseMode}>
              <Stack gap={1}>
              <Select
                id="ddlDiocese"
                label="Diocese"
                required
                placeholder="Select diocese"
                options={dioceseChoices}
                value={dioceseId}
                loading={dioceses.isFetching}
                onSearch={setDioceseSearch}
                onChange={(value) => { confirmDiscard(() => { selectDiocese(value) }) }}
              />
              {dioceseHint ? <Text size="xs" tone="muted">{dioceseHint}</Text> : null}
              </Stack>
            </Show>
            <Show when={parishMode}>
              <Stack gap={1}>
              <Select
                id="ddlParish"
                label="Parish"
                required
                placeholder="Select parish"
                options={parishChoices}
                value={parishId}
                loading={parishes.isFetching}
                onSearch={setParishSearch}
                onChange={(value) => { confirmDiscard(() => { selectParish(value) }) }}
              />
              {parishHint ? <Text size="xs" tone="muted">{parishHint}</Text> : null}
              </Stack>
            </Show>
            <Select id="ddlRole" label="Role" required placeholder="Select role" options={roleChoices} value={roleId} disabled={!rolesEnabled} loading={roles.isFetching} onChange={(value) => { confirmDiscard(() => { selectRole(value) }) }} />
        </FilterBar>
        <Show when={treeError}>
          <Alert tone="danger" title={PAGE_TITLE}>{errorMessage(treeError)}</Alert>
        </Show>
        <DataTable
          id="tblUserRights"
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
        <Show when={scopeNote !== undefined && !isEmpty}>
          <Text id="txtAllScopeNote" size="xs" tone="muted">{scopeNote}</Text>
        </Show>
        <Show when={hasLockedRow(rights)}>
          <Text id="txtLockedNote" size="xs" tone="muted">A role that must keep Read/Write access to User Rights (your own role, or the Admin role) cannot be lowered, so that row cannot be changed.</Text>
        </Show>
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
        message="The Changes You Made To The Rights Are Not Saved. Changing The Selection Will Discard Them."
        confirmLabel="Discard"
        tone="warning"
        onConfirm={handleConfirmDiscard}
        onCancel={() => { setPendingChange(null) }}
      />
      <ConfirmDialog
        id="dlgSaveAllScope"
        open={pendingSave !== null}
        title={confirmText.title}
        message={confirmText.message}
        confirmLabel="Save"
        tone="warning"
        loading={save.isPending}
        onConfirm={() => { void handleConfirmSave() }}
        onCancel={() => { setPendingSave(null) }}
      />
    </Stack>
  )
  //#endregion
}
