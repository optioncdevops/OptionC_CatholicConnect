import { useCallback, useMemo, useState } from 'react'
import { Save } from '@app/components/icons/fontAwesome'
import type { ColumnDef } from '@tanstack/react-table'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { DataTable } from '@app/components/dataTable'
import { notify } from '@app/components/feedback'
import { Select } from '@app/components/formControls'
import { FilterBar, Row, Show, Stack, Text } from '@app/components/layout'
import { Alert, Button, Icon } from '@app/components/ui'
import { toNumberOrUndefined } from '@app/utilities/valueConvert'
import { useCertificationPeriods, useCertificationSchools, useUpdateCertificationPeriod } from '../../hooks/useTraining'
import type { CertificationPeriodRow, CertificationRange } from '../../types/Training.types'
import { ALL_CERTIFICATION_SCHOOLS, certificationRangeOf, toCertificationPeriodInput } from '../../utils/trainingUtils'
import { validateCertificationRange } from '../../validators/Training.validator'

export interface CertificationPeriodsTabProps {
  /** The title of the page, used for the toasts and alerts. */
  pageTitle: string
  /** A period can be saved (Read/Write). */
  canWrite: boolean
}

/**
 * The PD Certification Periods tab (legacy `/pd-certification-periods`): the staff of the diocese's schools that share their data, with
 * the years of their current certification period, filtered by school. The years are changed on the row and saved one row at a time. A
 * person without a current period shows the diocese's default years and cannot be saved here, as on the legacy page (Inventory E, open
 * question 32). The legacy API answers the whole list, so the table works in the browser (client mode).
 */
export function CertificationPeriodsTab({ pageTitle, canWrite }: CertificationPeriodsTabProps) {
  //#region Hooks
  const schools = useCertificationSchools()
  const save = useUpdateCertificationPeriod()
  //#endregion

  //#region States
  const [school, setSchool] = useState<string>(ALL_CERTIFICATION_SCHOOLS)
  const [edits, setEdits] = useState<Record<string, CertificationRange>>({})
  const [savingKey, setSavingKey] = useState<string>()
  //#endregion

  //#region Functions
  const periods = useCertificationPeriods(toNumberOrUndefined(school) ?? -1)
  const endYearOptions = periods.data?.endYearOptions
  //#endregion

  //#region Handlers
  const handleRangeChange = useCallback((row: CertificationPeriodRow, change: Partial<CertificationRange>) => {
    setEdits((current) => ({ ...current, [row.key]: { ...certificationRangeOf(row, current), ...change } }))
  }, [])

  const { mutate: saveRange } = save
  const handleSave = useCallback((row: CertificationPeriodRow) => {
    const range = certificationRangeOf(row, edits)
    const problem = validateCertificationRange(range.startYear, range.endYear)
    if (problem) { notify.error(pageTitle, problem); return }
    setSavingKey(row.key)
    saveRange(toCertificationPeriodInput(row, range), {
      onSuccess: (result) => {
        notify.result(pageTitle, result)
        setEdits((current) => Object.fromEntries(Object.entries(current).filter(([key]) => key !== row.key)))
        setSavingKey(undefined)
      },
      onError: (e) => { notify.failure(pageTitle, e); setSavingKey(undefined) },
    })
  }, [edits, pageTitle, saveRange])
  //#endregion

  //#region Columns
  const columns = useMemo<ColumnDef<CertificationPeriodRow>[]>(() => [
    { id: 'school', header: 'School', accessorKey: 'school' },
    { id: 'name', header: 'Name', accessorKey: 'name' },
    {
      id: 'range',
      header: 'Certification Range',
      enableSorting: false,
      accessorFn: (row) => `${row.startYear} - ${row.endYear}`,
      cell: ({ row }) => {
        const range = certificationRangeOf(row.original, edits)
        const editable = canWrite && row.original.periodId > 0
        return (
          <Row gap={2} wrap>
            <Select id={`ddlStartYear${row.original.key}`} label="Start Year" hideLabel clearable={false} searchable={false} disabled={!editable} options={row.original.startYearOptions} value={range.startYear} onChange={(value) => { if (value) handleRangeChange(row.original, { startYear: value }) }} />
            <Text as="span" tone="muted">To</Text>
            <Select id={`ddlEndYear${row.original.key}`} label="End Year" hideLabel clearable={false} searchable={false} disabled={!editable} options={endYearOptions ?? []} value={range.endYear} onChange={(value) => { if (value) handleRangeChange(row.original, { endYear: value }) }} />
          </Row>
        )
      },
    },
    {
      id: 'save',
      header: 'Action',
      enableSorting: false,
      meta: { system: true, title: 'Action' },
      cell: ({ row }) => (row.original.periodId > 0 && canWrite
        ? <Button id={`btnSaveCertification${row.original.key}`} size="sm" variant="primary" startIcon={<Icon as={Save} />} loading={savingKey === row.original.key} onClick={() => { handleSave(row.original) }}>Save</Button>
        : <Text as="span" tone="muted">{row.original.periodId > 0 ? '-' : 'No Current Period'}</Text>),
    },
  ], [edits, savingKey, endYearOptions, canWrite, handleRangeChange, handleSave])
  //#endregion

  //#region Render
  const error = schools.error ?? periods.error
  return (
    <Stack gap={6}>
      <FilterBar>
        <Select id="filterCertificationSchool" label="School" placeholder="Select school" clearable={false} options={schools.data ?? []} value={school} onChange={(value) => { setSchool(value ?? ALL_CERTIFICATION_SCHOOLS); setEdits({}) }} loading={schools.isLoading} />
      </FilterBar>
      <Show when={error}>
        <Alert tone="danger" title={pageTitle}>{errorMessage(error)}</Alert>
      </Show>
      <DataTable
        id="tblCertificationPeriods"
        columns={columns}
        data={periods.data?.rows ?? []}
        getRowId={(row) => row.key}
        loading={periods.isLoading || periods.isFetching}
        searchPlaceholder="Search by school or name..."
        exportFileName="certification-periods"
        emptyTitle="No Staff Found"
        emptyDescription="No staff member of a school sharing its data has a certification period."
      />
    </Stack>
  )
  //#endregion
}
