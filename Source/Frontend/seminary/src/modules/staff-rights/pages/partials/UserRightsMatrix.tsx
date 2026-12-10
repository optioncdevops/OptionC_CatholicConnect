import { useMemo, useState } from 'react'
import type { ColumnDef } from '@tanstack/react-table'
import { Lock, Save, X } from '@app/components/icons/fontAwesome'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { DataTable } from '@app/components/dataTable'
import { notify } from '@app/components/feedback'
import { CommonCheckbox, FormActions } from '@app/components/formControls'
import { Row, Show, Stack, Text } from '@app/components/layout'
import { Alert, Badge, Button, Icon } from '@app/components/ui'
import { useSaveUserRights, useUserRights } from '../../hooks/useStaffRights'
import type { UserRightRow } from '../../types/StaffRights.types'
import { RIGHT_FEATURES, hasAllRights, setAllRights, toUserRightInput, toggleRight } from '../../utils/staffRightsUtils'

const TITLE = 'User Rights'

/** A line of the matrix: the "Change All Staff" line at the top, then one line per staff member. */
interface MatrixLine {
  id: string
  person: UserRightRow | null
}

/**
 * User Rights: one line per staff member with a tick for each menu, an All tick per person and a Change All Staff line that ticks a column for everyone.
 * The Administrator always has full permissions; the Confidential Documents right is a column of its own. Changes apply at the next sign-in.
 * Seminary API: `Staff/GetUserRights` and `Staff/SaveUserRights`.
 */
export function UserRightsMatrix() {
  //#region Hooks
  const { data = [], isLoading, error } = useUserRights()
  const save = useSaveUserRights()
  //#endregion

  //#region States
  const [draft, setDraft] = useState<UserRightRow[] | null>(null)
  //#endregion

  //#region Functions
  const rows = useMemo(() => draft ?? data, [draft, data])
  const editable = rows.filter((row) => !row.administrator)
  const lines: MatrixLine[] = useMemo(() => [{ id: 'all', person: null }, ...rows.map((row) => ({ id: String(row.staffId), person: row }))], [rows])
  const update = (change: (row: UserRightRow) => UserRightRow, staffId?: number) => {
    setDraft(rows.map((row) => (row.administrator || (staffId !== undefined && row.staffId !== staffId) ? row : change(row))))
  }
  //#endregion

  //#region Handlers
  const handleSave = () => {
    save.mutate(editable.map(toUserRightInput), {
      onSuccess: (result) => { notify.result(TITLE, result); setDraft(null) },
      onError: (e) => { notify.failure(TITLE, e) },
    })
  }
  //#endregion

  //#region Columns
  // Built on every render: each cell reads the draft of this render (the matrix is a few dozen cells).
  const buildColumns = (): ColumnDef<MatrixLine>[] => {
    const everyone = (test: (row: UserRightRow) => boolean) => editable.length > 0 && editable.every(test)
    const tick = (id: string, label: string, checked: boolean, onChange: (on: boolean) => void, disabled = false) => (
      <CommonCheckbox name={id} label={label} hideLabel hideErrorMessage checked={checked} disabled={disabled || save.isPending} onCheckedChange={onChange} />
    )
    const menuColumn = ({ id: featureId, label }: { id: number; label: string }): ColumnDef<MatrixLine> => ({
      id: `feature${String(featureId)}`,
      header: label,
      enableSorting: false,
      meta: { align: 'center' },
      cell: ({ row: { original: line } }) => {
        if (!line.person) return tick(`chkAll${label}`, `${label} For All Staff`, everyone((row) => row.featureIds.includes(featureId)), (on) => { update((row) => toggleRight(row, featureId, on)) })
        const person = line.person
        return tick(`chk${label}${String(person.staffId)}`, `${label} For ${person.name}`, person.featureIds.includes(featureId), (on) => { update((row) => toggleRight(row, featureId, on), person.staffId) }, person.administrator)
      },
    })
    return [
      {
        id: 'staff',
        header: 'Staff',
        enableSorting: false,
        cell: ({ row: { original: line } }) => (line.person
          ? <Stack gap={0}><Text weight="semibold">{line.person.name}</Text><Text size="xs" tone="muted">{line.person.roleLabel}</Text></Stack>
          : <Text weight="bold" tone="primary">Change All Staff</Text>),
      },
      {
        id: 'allMenus',
        header: 'All',
        enableSorting: false,
        meta: { align: 'center' },
        cell: ({ row: { original: line } }) => {
          if (!line.person) return tick('chkAllMenusAllStaff', 'Every Menu For All Staff', everyone(hasAllRights), (on) => { update((row) => setAllRights(row, on)) })
          const person = line.person
          if (person.administrator) return <Badge tone="primary">Administrator With Full Permissions</Badge>
          return tick(`chkAllMenus${String(person.staffId)}`, `Every Menu For ${person.name}`, hasAllRights(person), (on) => { update((row) => setAllRights(row, on), person.staffId) })
        },
      },
      ...RIGHT_FEATURES.map(menuColumn),
      {
        id: 'confidential',
        header: 'Confidential Documents',
        enableSorting: false,
        meta: { align: 'center' },
        cell: ({ row: { original: line } }) => {
          if (!line.person) return tick('chkAllConfidential', 'Confidential Documents For All Staff', everyone((row) => row.confidential), (on) => { update((row) => ({ ...row, confidential: on })) })
          const person = line.person
          return tick(`chkConfidential${String(person.staffId)}`, `Confidential Documents For ${person.name}`, person.confidential, (on) => { update((row) => ({ ...row, confidential: on }), person.staffId) }, person.administrator)
        },
      },
    ]
  }
  const columns = buildColumns()
  //#endregion

  //#region Render
  return (
    <Stack gap={4}>
      <Alert tone="info" title="Three Rights That Never Change">
        <Stack gap={1}>
          <Row gap={2}><Icon as={Lock} /><Text>The Administrator always keeps every right.</Text></Row>
          <Row gap={2}><Icon as={Lock} /><Text>A seminarian always sees only his own record.</Text></Row>
          <Row gap={2}><Icon as={Lock} /><Text>A spiritual director is always excluded from his directee's evaluations and votes.</Text></Row>
        </Stack>
      </Alert>
      <Show when={error}>
        <Alert tone="danger" title={TITLE}>{errorMessage(error)}</Alert>
      </Show>
      <DataTable
        id="tblUserRights"
        columns={columns}
        data={lines}
        getRowId={(line) => line.id}
        loading={isLoading}
        searchable={false}
        columnMenu={false}
        hidePrint
        emptyTitle="No Staff"
        footer={(
          <FormActions variant="footer" status={<Text size="xs" tone="muted">Changes take effect at the next sign-in.</Text>}>
            <Button id="btnSaveUserRights" startIcon={<Icon as={Save} />} loading={save.isPending} disabled={draft === null} onClick={handleSave}>Save</Button>
            <Button id="btnCancelUserRights" variant="outline" startIcon={<Icon as={X} />} disabled={draft === null || save.isPending} onClick={() => { setDraft(null) }}>Cancel</Button>
          </FormActions>
        )}
      />
    </Stack>
  )
  //#endregion
}
