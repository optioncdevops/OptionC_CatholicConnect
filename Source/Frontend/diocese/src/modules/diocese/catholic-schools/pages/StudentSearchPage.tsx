import { useMemo, useState, type KeyboardEvent } from 'react'
import { Search } from '@app/components/icons/fontAwesome'
import type { ColumnDef } from '@tanstack/react-table'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { DataTable } from '@app/components/dataTable'
import { InputField } from '@app/components/formControls'
import { FilterAction, FilterBar, PageHeader, PagePanel, Show, Stack } from '@app/components/layout'
import { Alert, Button, EmptyState, Icon } from '@app/components/ui'
import { formatDate } from '@app/utilities/dateFormat'
import { useStudentSearch } from '../hooks/useCatholicSchools'
import type { StudentHit } from '../types/CatholicSchool.types'
import { STUDENT_SEARCH_LIMITS, validateStudentSearch } from '../validators/CatholicSchool.validator'

const PAGE_TITLE = 'Student Search'

/**
 * Students, prospects and alumni of the diocese's schools that share their data, from the legacy school system (legacy `/student-search`;
 * menu "Catholic Schools" > "Student Search", feature 49). A search is a last name, "Last, First" or an OptionC id of 2 to 50 characters;
 * the legacy SQL wildcards are refused so a search cannot list the whole diocese. The legacy API answers every match at once, so the table
 * pages in the browser, in the legacy order (an exact last name first).
 */
export default function StudentSearchPage() {
  //#region States
  const [text, setText] = useState('')
  const [submitted, setSubmitted] = useState<string | undefined>(undefined)
  const [textError, setTextError] = useState<string | undefined>(undefined)
  //#endregion

  //#region Functions
  const search = useStudentSearch(submitted)
  //#endregion

  //#region Handlers
  const handleSearch = () => {
    const problem = validateStudentSearch(text)
    setTextError(problem)
    if (!problem) setSubmitted(text.trim())
  }

  const handleKeyDown = (event: KeyboardEvent<HTMLInputElement>) => {
    if (event.key === 'Enter') handleSearch()
  }
  //#endregion

  //#region Columns
  const columns = useMemo<ColumnDef<StudentHit>[]>(() => [
    { id: 'id', header: 'OptionC Id', accessorKey: 'id' },
    { id: 'dioceseUserId', header: 'Diocese Id', accessorKey: 'dioceseUserId' },
    { id: 'name', header: 'Student', accessorKey: 'name' },
    { id: 'dateOfBirth', header: 'Date Of Birth', accessorFn: (student) => formatDate(student.dateOfBirth) },
    { id: 'grade', header: 'Grade', accessorKey: 'grade' },
    { id: 'status', header: 'Type', accessorKey: 'status' },
    { id: 'schoolId', header: 'School Id', accessorFn: (student) => student.schoolId ?? '' },
    { id: 'schoolName', header: 'School Name', accessorKey: 'schoolName' },
    { id: 'enabled', header: 'Enabled', accessorFn: (student) => (student.enabled ? 'Yes' : 'No') },
    { id: 'disabledDate', header: 'Disabled Date', accessorFn: (student) => formatDate(student.disabledDate) },
    { id: 'address', header: 'Address', accessorKey: 'address', enableSorting: false },
    { id: 'city', header: 'City', accessorKey: 'city' },
    { id: 'father', header: 'Father', accessorKey: 'father' },
    { id: 'mother', header: 'Mother', accessorKey: 'mother' },
  ], [])
  //#endregion

  //#region Render
  return (
    <Stack gap={6}>
      <PageHeader id="txtPageTitle" title={PAGE_TITLE} />
      <Show when={search.error}>
        <Alert tone="danger" title={PAGE_TITLE}>{errorMessage(search.error)}</Alert>
      </Show>
      <PagePanel>
        <FilterBar>
          <InputField
            id="txtSearchStudents"
            label="Search"
            type="search"
            startIcon={<Icon as={Search} />}
            placeholder="Enter last name or last, first (ex: Doe, John)"
            value={text}
            maxLength={STUDENT_SEARCH_LIMITS.maxLength}
            error={textError}
            onChange={(event) => { setText(event.target.value) }}
            onKeyDown={handleKeyDown}
            autoFocus
          />
          <FilterAction flush>
            <Button id="btnSearchStudents" startIcon={<Icon as={Search} />} loading={search.isFetching} onClick={handleSearch}>Search</Button>
          </FilterAction>
        </FilterBar>
        {submitted === undefined ? (
          <EmptyState title="Search Students" description="Enter 2 or more characters of a last name, or an OptionC id." />
        ) : (
          <DataTable
            id="tblStudentSearch"
            level="secondary"
            columns={columns}
            data={search.data ?? []}
            getRowId={(row) => String(row.id)}
            loading={search.isLoading || search.isFetching}
            exportFileName="student-search"
            emptyTitle="No Students Found"
            emptyDescription="No student, prospect or alumnus of a school sharing its data matches this search."
          />
        )}
      </PagePanel>
    </Stack>
  )
  //#endregion
}
