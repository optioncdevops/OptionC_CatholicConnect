import { useMemo, useState } from 'react'
import { BellRing, X } from '@app/components/icons/fontAwesome'
import { useLocation, useNavigate } from 'react-router-dom'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { INITIAL_TABLE_STATE, type TableState } from '@app/components/dataTable'
import { CommonSwitch, MultiSelect, Select, toDropdownOptions } from '@app/components/formControls'
import { PageHeader, Row, Stack } from '@app/components/layout'
import { Alert, Button, Icon } from '@app/components/ui'
import { JobCardTable } from '../components/JobCardTable'
import { useFindJobs, useJobFilters } from '../hooks/useJobSearch'
import type { JobSearchFilters } from '../types/JobSearch.types'
import { JOB_ALERT_PATHS, findJobsStartFromState, toJobAlertStartState } from '../utils/jobAlertUtils'
import { INITIAL_JOB_SEARCH_FILTERS, hasJobFilters, lookupOptions, toJobSearchQuery } from '../utils/jobSearchUtils'
import { CLOSING_SOON_DAYS, DEFAULT_JOB_SORT, HIRING_KIND_OPTIONS, JOB_SORT_OPTIONS, POSTED_WITHIN_OPTIONS } from '../validators/JobSearch.validator'

const PAGE_TITLE = 'Find Jobs'

/**
 * Find Jobs (`/jobs`, Job Seekers only): the open jobs the seeker may see (the server applies the visibility rule), searched by title or employer
 * (debounced), filtered by category, employment types, workplace types, hiring for, diocese, posted within and closing soon, sorted (Newest, Closing Soon,
 * Title A To Z) and paged on the server. Each row has a Save toggle; a click opens the job page. Save As Alert (JP6) opens Add Job Alert (`/add-job-alert`) with the search
 * and the filters in `location.state` (Posted Within, Closing Soon and the sort are not alert filters); Show In Find Jobs of Alert Jobs opens this page with the alert's search and
 * filters in `location.state`.
 */
export default function FindJobsPage() {
  //#region Hooks
  const navigate = useNavigate()
  const { state: locationState } = useLocation()
  const filterOptions = useJobFilters()
  //#endregion

  //#region States
  const [start] = useState(() => findJobsStartFromState(locationState))
  const [state, setState] = useState<TableState>(() => ({ ...INITIAL_TABLE_STATE, search: start?.search ?? INITIAL_TABLE_STATE.search }))
  const [filters, setFilters] = useState<JobSearchFilters>(() => start?.filters ?? INITIAL_JOB_SEARCH_FILTERS)
  const { data, isLoading, isFetching, error, refetch } = useFindJobs(toJobSearchQuery(filters, state))
  //#endregion

  //#region Functions
  const categories = useMemo(() => lookupOptions(filterOptions.data?.categories), [filterOptions.data])
  const employmentTypes = useMemo(() => toDropdownOptions(lookupOptions(filterOptions.data?.employmentTypes)), [filterOptions.data])
  const workplaceTypes = useMemo(() => toDropdownOptions(lookupOptions(filterOptions.data?.workplaceTypes)), [filterOptions.data])
  const dioceses = useMemo(() => lookupOptions(filterOptions.data?.dioceses), [filterOptions.data])
  //#endregion

  //#region Handlers
  /** A filter change returns to the first page. */
  const changeFilter = <K extends keyof JobSearchFilters>(name: K, value: JobSearchFilters[K]) => {
    setFilters((current) => ({ ...current, [name]: value }))
    setState((current) => ({ ...current, pageIndex: 0 }))
  }

  const clearFilters = () => {
    setFilters((current) => ({ ...INITIAL_JOB_SEARCH_FILTERS, sortBy: current.sortBy }))
    setState((current) => ({ ...current, pageIndex: 0 }))
  }
  //#endregion

  //#region Render
  return (
    <Stack gap={6}>
      <PageHeader
        id="txtPageTitle"
        title={PAGE_TITLE}
        actions={
          <Row gap={2} wrap>
            <Button id="btnSaveAsAlert" startIcon={<Icon as={BellRing} />} onClick={() => { void navigate(JOB_ALERT_PATHS.add, { state: toJobAlertStartState(filters, state.search) }) }}>Save As Alert</Button>
            <Button id="btnClearJobFilters" variant="outline" startIcon={<Icon as={X} />} disabled={!hasJobFilters(filters)} onClick={clearFilters}>Clear Filters</Button>
          </Row>
        }
      />
      {filterOptions.error ? <Alert tone="danger" title={PAGE_TITLE}>{errorMessage(filterOptions.error)}</Alert> : null}
      <JobCardTable
        id="tblFindJobs"
        pageTitle={PAGE_TITLE}
        rows={data?.items ?? []}
        total={data?.totalCount ?? 0}
        state={state}
        onStateChange={setState}
        loading={isLoading || isFetching}
        error={error ? errorMessage(error) : null}
        onRetry={() => { void refetch() }}
        searchable
        filters={
          <>
            <Select id="filterJobSort" label="Sort By" value={filters.sortBy} onChange={(value) => { changeFilter('sortBy', value ?? DEFAULT_JOB_SORT) }} options={JOB_SORT_OPTIONS} searchable={false} clearable={false} />
            <Select id="filterJobCategory" label="Category" placeholder="All" value={filters.categoryId} onChange={(value) => { changeFilter('categoryId', value ?? '') }} options={categories} />
            <MultiSelect name="filterJobEmploymentTypes" label="Employment Types" placeholder="All" options={employmentTypes} value={filters.employmentTypeIds} onValueChange={(value) => { changeFilter('employmentTypeIds', value) }} />
            <MultiSelect name="filterJobWorkplaceTypes" label="Workplace Types" placeholder="All" options={workplaceTypes} value={filters.workplaceTypeIds} onValueChange={(value) => { changeFilter('workplaceTypeIds', value) }} />
            <Select id="filterJobHiringKind" label="Hiring For" placeholder="All" value={filters.hiringKind} onChange={(value) => { changeFilter('hiringKind', value ?? '') }} options={HIRING_KIND_OPTIONS} searchable={false} />
            <Select id="filterJobDiocese" label="Diocese" placeholder="All" value={filters.dioceseId} onChange={(value) => { changeFilter('dioceseId', value ?? '') }} options={dioceses} />
            <Select id="filterJobPostedWithin" label="Posted Within" placeholder="Any Time" value={filters.postedWithinDays} onChange={(value) => { changeFilter('postedWithinDays', value ?? '') }} options={POSTED_WITHIN_OPTIONS} searchable={false} />
            <CommonSwitch name="filterJobClosingSoon" label={`Closing Within ${String(CLOSING_SOON_DAYS)} Days`} checked={filters.closingSoon} onCheckedChange={(checked) => { changeFilter('closingSoon', checked) }} fieldAligned />
          </>
        }
        emptyTitle="No Jobs Found"
        emptyDescription="Try a different search or fewer filters."
      />
    </Stack>
  )
  //#endregion
}
