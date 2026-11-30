import { Printer } from '@app/components/icons/fontAwesome'
import { InputField, Select } from '@app/components/formControls'
import { ReportViewer, useReportFilters } from '@app/components/integrations'
import { FilterAction, FilterBar, PageHeader, Stack } from '@app/components/layout'
import { Button, Icon } from '@app/components/ui'
import { DIOCESE_REPORT_LIMITS } from '../validators/Diocese.validator'
import { DIOCESE_LIST_REPORT, DIOCESE_REPORT_STATUS_OPTIONS, INITIAL_DIOCESE_REPORT_FILTERS } from '../utils/dioceseUtils'

const PAGE_TITLE = 'Diocese Report'

/** Diocese Report: choose the dioceses (Search, Status) and press Print to see the Diocese List report. */
export default function DioceseReportPage() {
  //#region States
  const { filters, setFilter, printedFilters, print } = useReportFilters(INITIAL_DIOCESE_REPORT_FILTERS)
  //#endregion

  //#region Render
  return (
    <Stack gap={6}>
      <PageHeader id="txtPageTitle" title={PAGE_TITLE} description="Choose the dioceses and print the list." />

      <FilterBar>
        <InputField
          id="txtSearchDioceseReport"
          label="Search"
          placeholder="Enter code or name"
          autoFocus
          maxLength={DIOCESE_REPORT_LIMITS.search}
          value={filters.search}
          onChange={(event) => { setFilter('search', event.target.value) }}
        />
        <Select
          id="ddlStatus"
          label="Status"
          placeholder="Select status"
          searchable={false}
          options={[...DIOCESE_REPORT_STATUS_OPTIONS]}
          value={filters.isClosed}
          onChange={(value) => { setFilter('isClosed', value) }}
        />
        <FilterAction>
          <Button id="btnPrintDioceseReport" startIcon={<Icon as={Printer} />} onClick={print}>Print</Button>
        </FilterAction>
      </FilterBar>

      <ReportViewer id="cardDioceseReport" report={DIOCESE_LIST_REPORT} parameters={printedFilters} />
    </Stack>
  )
  //#endregion
}
