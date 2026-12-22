import type { ReactNode } from 'react'
import { BarChartCard, DonutChartCard } from '@app/components/charts'
import { Stack, Text } from '@app/components/layout'
import { CardCell, CardGrid } from '@app/components/workspace'
import type { CensusReport, CensusSectionKey, CensusTabKey, CensusTable } from '../../types/CensusFigure.types'
import { CENSUS_SECTIONS, ageChart, genderChart, isSectionShown, movementChart, tableSpan } from '../../utils/censusFigureUtils'
import { CensusFigureCard } from './CensusFigureCard'
import { CensusTrendChart } from './CensusTrendChart'

export interface CensusSectionsProps {
  report: CensusReport
  tables: CensusTable[]
  tab: CensusTabKey
}

/** The report in parts, in order: Overview, Demographics, Sacraments, Population Movement, Participation & Trends. Under All Statistics each part has its heading; a single tab shows its part alone. */
export function CensusSections({ report, tables, tab }: CensusSectionsProps) {
  //#region Functions
  const tableCells = (section: CensusSectionKey): ReactNode[] =>
    tables.filter((table) => table.section === section).map((table) => (
      <CardCell key={table.key} span={tableSpan(table)} stretch>
        <CensusFigureCard table={table} />
      </CardCell>
    ))

  const chartCells = (section: CensusSectionKey): { before: ReactNode[]; after: ReactNode[] } => {
    if (section === 'demographics') {
      return {
        before: [
          <CardCell key="gender" span="6" stretch>
            <DonutChartCard title="Gender Distribution" description={`Parishioners of ${report.parishName}`} data={genderChart(report.current)} totalLabel="Parishioners" />
          </CardCell>,
          <CardCell key="age" span="6" stretch>
            <BarChartCard title="Age Distribution" description="Parishioners by age group" data={ageChart(report.current)} />
          </CardCell>,
        ],
        after: [],
      }
    }
    if (section === 'movement') {
      return { before: [], after: [<CardCell key="movement" span="7" stretch><BarChartCard title="Movement In The Year" description="Registrations, births, transfers and deaths" data={movementChart(report.current)} /></CardCell>] }
    }
    if (section === 'participation') return { before: [], after: [<CardCell key="trend" span="7" stretch><CensusTrendChart report={report} /></CardCell>] }
    return { before: [], after: [] }
  }
  //#endregion

  //#region Render
  return (
    <Stack gap={6}>
      {CENSUS_SECTIONS.filter((section) => isSectionShown(tab, section.key)).map((section) => {
        const charts = chartCells(section.key)
        return (
          <Stack key={section.key} gap={3}>
            {tab === 'all' && (
              <Stack gap={0}>
                <Text id={`txtCensusSection${section.key}`} as="h3" size="lg" weight="bold">{section.title}</Text>
                <Text tone="muted">{section.description}</Text>
              </Stack>
            )}
            <CardGrid>
              {charts.before}
              {tableCells(section.key)}
              {charts.after}
            </CardGrid>
          </Stack>
        )
      })}
    </Stack>
  )
  //#endregion
}
