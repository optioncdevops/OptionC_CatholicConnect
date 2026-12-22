import { useMemo, useState } from 'react'
import { ChartColumn } from '@app/components/icons/fontAwesome'
import { zodResolver } from '@hookform/resolvers/zod'
import { useForm, type FieldErrors } from 'react-hook-form'
import type { ColumnDef } from '@tanstack/react-table'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { DataTable, INITIAL_TABLE_STATE, type TableState } from '@app/components/dataTable'
import { notify } from '@app/components/feedback'
import { Form, FormSelect, FormSpan, FormTextField } from '@app/components/formControls'
import { FilterAction, FilterBar, Grid, PageHeader, Show, Stack } from '@app/components/layout'
import { Alert, Badge, Button, Icon } from '@app/components/ui'
import { formatDate } from '@app/utilities/dateFormat'
import { collectFieldErrorMessages } from '@app/utilities/formErrors'
import { useParishMembers } from '../hooks/useReports'
import type { MemberListReportRow, ParishMemberReportFormValues } from '../types/Report.types'
import {
  GENDER_FILTER_OPTIONS,
  MARITAL_FILTER_OPTIONS,
  REPORT_PATHS,
  defaultParishMemberFilters,
  genderText,
  maritalStatusText,
  statusText,
  toParishMemberFilter,
  toParishMemberQuery,
} from '../utils/reportUtils'
import { parishMemberReportSchema } from '../validators/Report.validator'
import { ReportActions } from './partials/ReportActions'

const PAGE_TITLE = 'Parish Member Report'

/**
 * Parish Member Report (legacy `parish-member-custom-report`, feature 96): the members of the parish filtered by the date they were added, the date of birth,
 * the gender and the marital status, each optional ("All" really means all: the legacy sent all genders as male). Paged, searched and sorted on the server
 * (`name`, `familyName`, `code`, `registeredOn`, `dateOfBirth`, `status`), with Print and Export To Excel.
 */
export default function ParishMemberReportPage() {
  //#region States
  const [filters, setFilters] = useState<ParishMemberReportFormValues>(defaultParishMemberFilters)
  const [state, setState] = useState<TableState>(INITIAL_TABLE_STATE)
  const { data, isLoading, isFetching, error } = useParishMembers(toParishMemberQuery(filters, state))
  //#endregion

  //#region Form
  const { control, handleSubmit } = useForm<ParishMemberReportFormValues>({ resolver: zodResolver(parishMemberReportSchema), defaultValues: filters })
  //#endregion

  //#region Handlers
  const apply = (values: ParishMemberReportFormValues) => {
    setFilters(values)
    setState((current) => ({ ...current, pageIndex: 0 }))
  }
  const onInvalid = (errors: FieldErrors<ParishMemberReportFormValues>) => { notify.error(PAGE_TITLE, collectFieldErrorMessages(errors)) }
  //#endregion

  //#region Columns
  const columns = useMemo<ColumnDef<MemberListReportRow>[]>(() => [
    { id: 'code', header: 'Code', accessorKey: 'code' },
    { id: 'name', header: 'Member Name', accessorKey: 'fullName' },
    { id: 'familyName', header: 'Family Name', accessorKey: 'familyName' },
    { id: 'gender', header: 'Gender', accessorFn: (row) => genderText(row.gender), enableSorting: false },
    { id: 'maritalStatus', header: 'Marital Status', accessorFn: (row) => maritalStatusText(row.maritalStatus), enableSorting: false },
    { id: 'mobile', header: 'Mobile Number', accessorKey: 'mobile', enableSorting: false },
    { id: 'dateOfBirth', header: 'Date Of Birth', accessorFn: (row) => formatDate(row.dateOfBirth) },
    { id: 'registeredOn', header: 'Registered Date', accessorFn: (row) => formatDate(row.registeredOn) },
    { id: 'city', header: 'City', accessorKey: 'city', enableSorting: false },
    { id: 'status', header: 'Status', accessorFn: (row) => statusText(row.isActive), cell: ({ row }) => <Badge tone={row.original.isActive ? 'success' : 'neutral'}>{statusText(row.original.isActive)}</Badge> },
  ], [])
  //#endregion

  //#region Render
  return (
    <Stack gap={6}>
      <PageHeader id="txtPageTitle" title={PAGE_TITLE} />
      <Form id="formParishMemberReport" onSubmit={(e) => { void handleSubmit(apply, onInvalid)(e) }}>
        <FilterBar>
          <FormSpan>
            <Grid cols={4} align="end">
              <FormTextField control={control} id="dtpRegisteredFrom" name="fromDate" label="Registered From" type="date" autoFocus placeholder="Select registered from" />
              <FormTextField control={control} id="dtpRegisteredTo" name="toDate" label="Registered To" type="date" placeholder="Select registered to" />
              <FormTextField control={control} id="dtpBirthFrom" name="birthFromDate" label="Date Of Birth From" type="date" placeholder="Select date of birth from" />
              <FormTextField control={control} id="dtpBirthTo" name="birthToDate" label="Date Of Birth To" type="date" placeholder="Select date of birth to" />
              <FormSelect control={control} id="ddlGender" name="gender" label="Gender" placeholder="All" options={GENDER_FILTER_OPTIONS} />
              <FormSelect control={control} id="ddlMaritalStatus" name="maritalStatus" label="Marital Status" placeholder="All" options={MARITAL_FILTER_OPTIONS} />
              <FilterAction flush>
                <Button startIcon={<Icon as={ChartColumn} />} id="btnShowReport" type="submit" variant="primary" loading={isFetching}>Show Report</Button>
              </FilterAction>
            </Grid>
          </FormSpan>
        </FilterBar>
      </Form>
      <Show when={error}>
        <Alert tone="danger" title={PAGE_TITLE}>{errorMessage(error)}</Alert>
      </Show>
      <DataTable
        id="tblParishMemberReport"
        columns={columns}
        data={data?.items ?? []}
        getRowId={(row) => String(row.id)}
        loading={isLoading || isFetching}
        toolbarActions={<ReportActions request={{ kind: 'parishMembers', filter: toParishMemberFilter(filters, state) }} pageTitle={PAGE_TITLE} backTo={REPORT_PATHS.parishMembers} disabled={!data || data.totalCount === 0} />}
        emptyTitle="No Members Found"
        emptyDescription="Try different filters or search."
        server={{ total: data?.totalCount ?? 0, state, onStateChange: setState }}
      />
    </Stack>
  )
  //#endregion
}
