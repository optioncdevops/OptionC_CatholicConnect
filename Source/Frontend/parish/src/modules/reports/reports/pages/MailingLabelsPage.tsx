import { useState } from 'react'
import { Tags } from '@app/components/icons/fontAwesome'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { Select } from '@app/components/formControls'
import { FilterAction, FilterBar, PageHeader, PagePanel, Show, Stack } from '@app/components/layout'
import { Alert, Button, Icon, LabelSheet } from '@app/components/ui'
import { useMailingLabels } from '../hooks/useReports'
import type { MailingLabelQuery } from '../types/Report.types'
import { MAILING_LABEL_TARGET_OPTIONS, mailingLabelFormatOptions, mailingLabelItems, toMailingLabelFormat, toMailingLabelTarget } from '../utils/reportUtils'

const PAGE_TITLE = 'Mailing Labels'

/** The person format a target that has no family falls back to (name with the address). */
const PERSON_FORMAT = '2'

/**
 * Mailing Labels (legacy `mailing-labels`, feature 71; P75): the Target and Label Format selects (the five legacy formats; a family format, one label per
 * family, only for the families and the members) and Generate Labels, which reads the labels of the parish and lays them out on Avery 5160 sheets printed by the
 * browser (the legacy rendered a PDF on the server into a public folder). More than 3,000 labels are refused with the API's message.
 */
export default function MailingLabelsPage() {
  //#region States
  const [target, setTarget] = useState('1')
  const [format, setFormat] = useState('1')
  const [query, setQuery] = useState<MailingLabelQuery>()
  const { data, isFetching, error, refetch } = useMailingLabels(query)
  //#endregion

  //#region Handlers
  const changeTarget = (value: string) => {
    setTarget(value)
    setQuery(undefined)
    if (!mailingLabelFormatOptions(value).some((option) => option.value === format)) setFormat(PERSON_FORMAT)
  }
  /** Generate Labels always reads the labels again: the same target and format refetch, a changed one starts a new read. */
  const generate = () => {
    const next: MailingLabelQuery = { target: toMailingLabelTarget(target), format: toMailingLabelFormat(format) }
    if (query !== undefined && query.target === next.target && query.format === next.format) void refetch()
    else setQuery(next)
  }
  //#endregion

  //#region Render
  return (
    <Stack gap={6}>
      <PageHeader id="txtPageTitle" title={PAGE_TITLE} />
      <PagePanel>
        <FilterBar>
          <Select id="ddlTarget" label="Target" value={target} options={[...MAILING_LABEL_TARGET_OPTIONS]} searchable={false} clearable={false} onChange={(value) => { changeTarget((value ?? '')) }} />
          <Select id="ddlLabelFormat" label="Label Format" value={format} options={[...mailingLabelFormatOptions(target)]} searchable={false} clearable={false} onChange={(value) => { setFormat((value ?? '')); setQuery(undefined) }} />
          <FilterAction flush>
            <Button id="btnGenerateLabels" variant="primary" startIcon={<Icon as={Tags} />} loading={isFetching} onClick={generate}>Generate Labels</Button>
          </FilterAction>
        </FilterBar>
        <Show when={query !== undefined && error}>
          <Alert tone="danger" title={PAGE_TITLE}>{errorMessage(error)}</Alert>
        </Show>
      </PagePanel>
      <Show when={query !== undefined && data}>
        <LabelSheet id="docMailingLabels" title={PAGE_TITLE} labels={mailingLabelItems(data ?? [])} printButtonId="btnPrintLabels" emptyText="No Labels To Print For This Target." />
      </Show>
    </Stack>
  )
  //#endregion
}
