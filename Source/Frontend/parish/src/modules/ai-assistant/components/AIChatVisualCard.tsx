import { FigureBand } from '@app/components/portal'
import { useMemo, useState } from 'react'
import type { ColumnDef } from '@tanstack/react-table'
import { ChartColumn, List, TrendingUp } from '@app/components/icons/fontAwesome'
import { ALL_ROWS_PAGE_SIZE, DataTable } from '@app/components/dataTable'
import { Heading, Row, Show, Stack, Text } from '@app/components/layout'
import { Icon, ProgressBar, TabPanel, Tabs, TertiaryCard, type TabItem } from '@app/components/ui'
import { intToText } from '@app/utilities/valueConvert'
import type { AIVisualBar, AIVisualCard } from '../types/AIAssistant.types'
import { aiVisualBarMax } from '../utils/aiAssistantUtils'

type VisualView = 'chart' | 'table'

export interface AIChatVisualCardProps {
  /** The message the card belongs to (it makes the ids unique). */
  messageKey: string
  card: AIVisualCard
}

/**
 * The figures a data answer used, as a card: the headline figures as tiles and each group of figures that share a scale as a bar chart (the bars are as long as their value is large next to the largest of the chart, and every
 * bar names its figure and its number, so nothing is only in colour or length). A card with a chart has a Bar Chart / Table switch: the table lists the same labels and numbers. The server's key observations (none for a
 * card of one or two figures) and the source of the figures come under them. The server builds the card from the rows the portal's own procedure returned for the person's role, so every number is the portal's own; nothing
 * is calculated or worded here. Plain text only.
 */
export function AIChatVisualCard({ messageKey, card }: AIChatVisualCardProps) {
  //#region Hooks
  const tabsId = `tabsAIVisual${messageKey}`
  const chartTabId = `tabAIVisual${messageKey}Chart`
  const tableTabId = `tabAIVisual${messageKey}Table`
  const viewItems = useMemo<TabItem<VisualView>[]>(() => [
    { key: 'chart', id: chartTabId, label: 'Bar Chart', icon: <Icon as={ChartColumn} size="sm" /> },
    { key: 'table', id: tableTabId, label: 'Table', icon: <Icon as={List} size="sm" /> },
  ], [chartTabId, tableTabId])
  //#endregion

  //#region States
  const [view, setView] = useState<VisualView>('chart')
  //#endregion

  //#region Columns
  const columns = useMemo<ColumnDef<AIVisualBar>[]>(() => [
    { id: 'label', header: 'Label', accessorKey: 'label' },
    { id: 'value', header: 'Value', accessorFn: (bar) => intToText(bar.value), meta: { align: 'right' } },
  ], [])
  //#endregion

  //#region Render
  if (card.kpis.length === 0 && card.charts.length === 0) return null
  const observations = card.observations ?? []
  return (
    <TertiaryCard id={`cardAIVisual${messageKey}`} title={card.title} footer={card.source ? <Text size="xs" tone="muted">Source: {card.source}</Text> : undefined}>
      <Stack gap={4}>
        <Show when={card.kpis.length > 0}>
          <FigureBand
            id="secAIChatVisualCardFigures"
            items={card.kpis.map((kpi) => ({ id: `crdAIChatVisualCard${kpi.label}`, label: kpi.label, value: intToText(kpi.value), icon: <Icon as={TrendingUp} />, hint: kpi.hint === '' ? undefined : kpi.hint, zero: kpi.value === 0 }))}
          />
        </Show>
        <Show when={card.charts.length > 0}>
          <Tabs id={tabsId} items={viewItems} value={view} onChange={setView} />
          <TabPanel tabsId={tabsId} tabKey={view} tabId={view === 'chart' ? chartTabId : tableTabId}>
            <Stack gap={4}>
              {card.charts.map((chart, chartIndex) => (
                <Stack key={chart.title} gap={2}>
                  <Text size="xs" tone="muted" weight="semibold">{chart.title}</Text>
                  {view === 'chart'
                    ? chart.bars.map((bar) => (
                      <Stack key={bar.label} gap={1}>
                        <Row justify="between" gap={2}>
                          <Text size="xs">{bar.label}</Text>
                          <Text size="xs" weight="semibold">{intToText(bar.value)}</Text>
                        </Row>
                        <ProgressBar value={bar.value} max={aiVisualBarMax(chart)} />
                      </Stack>
                    ))
                    : <DataTable id={`tblAIVisual${messageKey}C${String(chartIndex + 1)}`} embedded columns={columns} data={chart.bars} getRowId={(bar) => bar.label} searchable={false} columnMenu={false} hidePrint initialPageSize={ALL_ROWS_PAGE_SIZE} />}
                </Stack>
              ))}
            </Stack>
          </TabPanel>
        </Show>
        <Show when={observations.length > 0}>
          <Stack gap={2}>
            <Heading level={4}>Key Observations</Heading>
            {observations.map((observation) => <Text key={observation} size="xs" tone="muted">{observation}</Text>)}
          </Stack>
        </Show>
      </Stack>
    </TertiaryCard>
  )
  //#endregion
}
