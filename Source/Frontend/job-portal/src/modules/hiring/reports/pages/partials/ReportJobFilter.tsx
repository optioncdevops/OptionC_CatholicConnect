import { useMemo, useState } from 'react'
import type { FieldOption } from '@app/components/formControls'
import { Select } from '@app/components/formControls'
import { appConfig } from '@app/config/app.config'
import { useDebounce } from '@app/hooks/useDebounce'
import { useReportJobs } from '../../hooks/useReports'
import { jobPickerOptions, toJobPickerQuery } from '../../utils/reportUtils'

export interface ReportJobFilterProps {
  /** Id of the select (`filterApplicantReportJob`). */
  id: string
  /** The chosen job id as text ('' = every job). */
  value: string
  onChange: (value: string) => void
}

/** The Job filter of a report: the unit's jobs searched on the server through `Job/GetMyJobs` (as Applicants); cleared = every job. */
export function ReportJobFilter({ id, value, onChange }: ReportJobFilterProps) {
  //#region States
  const [search, setSearch] = useState('')
  const [chosen, setChosen] = useState<FieldOption | null>(null)
  const debouncedSearch = useDebounce(search, appConfig.searchDebounceMs)
  const jobs = useReportJobs(toJobPickerQuery(debouncedSearch))
  //#endregion

  //#region Functions
  const options = useMemo(() => jobPickerOptions(jobs.data, chosen), [jobs.data, chosen])
  //#endregion

  //#region Handlers
  const change = (next: string | null) => {
    setChosen(options.find((option) => option.value === next) ?? null)
    onChange(next ?? '')
  }
  //#endregion

  //#region Render
  return <Select id={id} label="Job" placeholder="All" options={options} value={value} onChange={change} onSearch={setSearch} loading={jobs.isFetching} />
  //#endregion
}
