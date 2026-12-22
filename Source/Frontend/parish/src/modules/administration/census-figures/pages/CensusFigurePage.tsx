import { useMemo, useState, type ReactNode } from 'react'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { downloadCsv } from '@app/components/dataTable'
import { notify } from '@app/components/feedback'
import { Select } from '@app/components/formControls'
import { ArrowRightLeft, ChartColumn, Download, Droplet, House, Printer, TrendingUp, UserCheck, UserPlus, Users } from '@app/components/icons/fontAwesome'
import { FilterAction, FilterBar, PageHeader, Row, Stack, StatCard, Text } from '@app/components/layout'
import { Alert, Badge, Button, Icon, PageSpinner, Tabs } from '@app/components/ui'
import { CardCell, CardGrid } from '@app/components/workspace'
import { useFeatureAccess } from '@app/hooks/useFeatureAccess'
import { useSession } from '@app/stores/sessionStore'
import { formatInteger } from '@app/utilities/numberFormat'
import { toPascalCase } from '@app/utilities/valueConvert'
import { useCensusOptions, useCensusReport } from '../hooks/useCensusFigures'
import type { CensusFilters, CensusScope, CensusTabKey } from '../types/CensusFigure.types'
import {
  CENSUS_TABS,
  CLUSTER_MENU_ROUTE,
  DEFAULT_CENSUS_FILTERS,
  DEFAULT_CENSUS_TAB,
  asOfText,
  censusCsvFileName,
  comparisonYearOptions,
  footerText,
  headlineHint,
  toCensusCsv,
  toCensusTables,
  toHeadlines,
  toYearOptions,
  withCensusYear,
} from '../utils/censusFigureUtils'
import { validateCensusFilters } from '../validators/CensusFigure.validator'
import { CensusSections } from './partials/CensusSections'

const PAGE_TITLE = 'Parish Census Figures'

/** The place of the page in the menu, above the title. */
const CENSUS_CRUMBS = [{ label: 'Administration' }, { label: 'Census Figures' }]

/** The icon of each tab. */
const TAB_ICONS: Record<CensusTabKey, ReactNode> = {
  all: <Icon as={ChartColumn} />,
  demographics: <Icon as={Users} />,
  sacraments: <Icon as={Droplet} />,
  movement: <Icon as={ArrowRightLeft} />,
  participation: <Icon as={TrendingUp} />,
}

/** The icon of each headline figure. */
const HEADLINE_ICONS: Record<string, ReactNode> = {
  households: <Icon as={House} />,
  parishioners: <Icon as={Users} />,
  active: <Icon as={UserCheck} />,
  newHouseholds: <Icon as={UserPlus} />,
}

const TAB_ITEMS = CENSUS_TABS.map((item) => ({ key: item.key, id: `tab${toPascalCase(item.key)}`, label: item.label, icon: TAB_ICONS[item.key] }))

/**
 * Parish Census Figures (menu "Census Figures", Administration): the yearly census of a parish, or of the whole cluster, set against an earlier year: four headline figures, then
 * the statistics in tabs (Demographics, Sacraments, Population Movement, Participation & Trends) with charts and tables. The filter is applied with View Report; Print / PDF prints
 * the page and Export CSV saves every table. PROTOTYPE: the figures come from sample data (`censusFigureService`), so the page shows a "Sample Data" mark.
 */
export default function CensusFigurePage() {
  //#region Hooks
  const parishName = useSession((state) => state.user?.parishName)
  const clusterAccess = useFeatureAccess(CLUSTER_MENU_ROUTE)
  const scope = useMemo<CensusScope>(() => ({ parishName: parishName ?? '', inCluster: clusterAccess.canRead }), [parishName, clusterAccess.canRead])
  const options = useCensusOptions(scope)
  //#endregion

  //#region States
  const [draft, setDraft] = useState<CensusFilters>(DEFAULT_CENSUS_FILTERS)
  const [applied, setApplied] = useState<CensusFilters>(DEFAULT_CENSUS_FILTERS)
  const [tab, setTab] = useState<CensusTabKey>(DEFAULT_CENSUS_TAB)
  const report = useCensusReport(applied, scope)
  //#endregion

  //#region Functions
  const data = report.data
  const tables = useMemo(() => (data ? toCensusTables(data) : []), [data])
  const yearOptions = useMemo(() => (options.data ? toYearOptions(options.data) : []), [options.data])
  const compareOptions = useMemo(() => (options.data ? comparisonYearOptions(options.data, draft.year) : []), [options.data, draft.year])
  //#endregion

  //#region Handlers
  const handleViewReport = () => {
    const problem = validateCensusFilters(draft)
    if (problem) notify.error(PAGE_TITLE, problem)
    else setApplied(draft)
  }

  const handleExport = () => {
    if (data) downloadCsv(toCensusCsv(data), censusCsvFileName(data))
  }
  //#endregion

  //#region Render
  if (options.isLoading || report.isLoading) return <PageSpinner />
  if (!options.data || !data) return <Alert tone="danger" title={PAGE_TITLE}>{errorMessage(options.error ?? report.error)}</Alert>

  return (
    <Stack gap={5}>
      <PageHeader
        id="txtPageTitle"
        title={PAGE_TITLE}
        breadcrumbs={CENSUS_CRUMBS}
        actions={(
          <>
            <Button id="btnPrintCensus" variant="outline" startIcon={<Icon as={Printer} />} onClick={() => { window.print() }}>Print / PDF</Button>
            <Button id="btnExportCensus" variant="primary" startIcon={<Icon as={Download} />} onClick={handleExport}>Export CSV</Button>
          </>
        )}
      />
      {report.error && <Alert tone="danger" title={PAGE_TITLE}>{errorMessage(report.error)}</Alert>}
      <FilterBar fit>
        <Select id="ddlCensusParish" label="Parish" clearable={false} options={options.data.parishes} disabled={options.data.parishes.length === 1} value={draft.parish} onChange={(value) => { setDraft((current) => ({ ...current, parish: value ?? '' })) }} />
        <Select id="ddlCensusYear" label="Census Year" clearable={false} options={yearOptions} value={draft.year} onChange={(value) => { setDraft((current) => withCensusYear(current, value ?? '')) }} />
        <Select id="ddlCensusCompareYear" label="Comparison Year" clearable={false} options={compareOptions} value={draft.compareYear} onChange={(value) => { setDraft((current) => ({ ...current, compareYear: value ?? '' })) }} />
        <FilterAction>
          <Button id="btnViewCensusReport" variant="primary" loading={report.isFetching} onClick={handleViewReport}>View Report</Button>
        </FilterAction>
      </FilterBar>
      <Row justify="between" wrap>
        <Text id="txtCensusOverview" as="h2" size="xl" weight="bold">Parish Census Overview</Text>
        <Row gap={3}>
          <Text tone="muted">{asOfText(data)}</Text>
          <Badge tone="neutral">Sample Data</Badge>
        </Row>
      </Row>
      <CardGrid>
        {toHeadlines(data).map((headline) => (
          <CardCell key={headline.key} span="3" stretch>
            <StatCard label={headline.label} value={formatInteger(headline.value)} icon={HEADLINE_ICONS[headline.key]} trend={headline.changePercent} hint={headlineHint(headline, data.compareYear)} />
          </CardCell>
        ))}
      </CardGrid>
      <Tabs id="navCensusFigures" items={TAB_ITEMS} value={tab} onChange={setTab} />
      <CensusSections report={data} tables={tables} tab={tab} />
      <Alert tone="info" title="Calculation Note">Figures represent illustrative census snapshots, not live parishioner records. Sacramental and participation figures cover the selected reporting year; demographic counts use registered parishioners.</Alert>
      <Row justify="between" wrap>
        <Text tone="muted">Catholic Connect • Parish Statistics</Text>
        <Text id="txtCensusFooter" tone="muted">{footerText(data)}</Text>
      </Row>
    </Stack>
  )
  //#endregion
}
