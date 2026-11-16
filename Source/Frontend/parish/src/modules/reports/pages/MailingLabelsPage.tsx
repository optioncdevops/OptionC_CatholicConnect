import { useState } from 'react'
import { Tags } from 'lucide-react'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { NativeSelect } from '@app/components/form'
import { Grid, PageHeader, Row, Show, Stack } from '@app/components/layout'
import { Alert, Button, PrimaryCard, Icon, LabelSheet } from '@app/components/ui'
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
  const { data, isFetching, error } = useMailingLabels(query)
  //#endregion

  //#region Handlers
  const changeTarget = (value: string) => {
    setTarget(value)
    if (!mailingLabelFormatOptions(value).some((option) => option.value === format)) setFormat(PERSON_FORMAT)
  }
  const generate = () => { setQuery({ target: toMailingLabelTarget(target), format: toMailingLabelFormat(format) }) }
  //#endregion

  //#region Render
  return (
    <Stack gap={6}>
      <PageHeader id="txtPageTitle" title={PAGE_TITLE} />
      <PrimaryCard>
        <Stack gap={4}>
          <Grid cols={2}>
            <NativeSelect id="ddlTarget" label="Target" value={target} options={[...MAILING_LABEL_TARGET_OPTIONS]} onChange={(e) => { changeTarget(e.target.value) }} />
            <NativeSelect id="ddlLabelFormat" label="Label Format" value={format} options={[...mailingLabelFormatOptions(target)]} onChange={(e) => { setFormat(e.target.value) }} />
          </Grid>
          <Row justify="end">
            <Button id="btnGenerateLabels" variant="primary" startIcon={<Icon as={Tags} />} loading={isFetching} onClick={generate}>Generate Labels</Button>
          </Row>
        </Stack>
      </PrimaryCard>
      <Show when={error}>
        <Alert tone="danger" title={PAGE_TITLE}>{errorMessage(error)}</Alert>
      </Show>
      <Show when={data}>
        <LabelSheet id="docMailingLabels" title={PAGE_TITLE} labels={mailingLabelItems(data ?? [])} printButtonId="btnPrintLabels" emptyText="No Labels To Print For This Target." />
      </Show>
    </Stack>
  )
  //#endregion
}
