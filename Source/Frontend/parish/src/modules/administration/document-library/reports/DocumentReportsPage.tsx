import { useMemo, useState } from 'react'
import { ArrowLeft } from '@app/components/icons/fontAwesome'
import { useNavigate } from 'react-router-dom'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { PageHeader, Show, Stack } from '@app/components/layout'
import { Alert, Button, Icon, TabPanel, Tabs, type TabItem } from '@app/components/ui'
import { useDocumentLibraryOptions } from '../hooks/useDocumentLibrary'
import { DOCUMENT_REPORT_TABS, lookupOptions } from '../utils/documentLibraryUtils'
import { DocumentActivityReport } from './partials/DocumentActivityReport'
import { ExpiringDocumentsReport } from './partials/ExpiringDocumentsReport'

const PAGE_TITLE = 'Document Reports'
const TABS_ID = 'tabsDocumentReports'

/** The tabs of the page. */
const REPORT_TABS: TabItem[] = [
  { key: DOCUMENT_REPORT_TABS.activity, id: 'tabDocumentActivity', label: 'Document Activity' },
  { key: DOCUMENT_REPORT_TABS.expiring, id: 'tabExpiringSoon', label: 'Expiring Soon' },
]

/**
 * Document Reports (`/document-reports`, reached from the Document Library, menu feature 320): Document Activity (the previews, downloads and users of each
 * document in a period of at most 366 days, the last 30 days first, by category) and Expiring Soon (the documents whose expiry day is ahead, soonest first). Both
 * lists are paged, sorted and searched on the server.
 */
export default function DocumentReportsPage() {
  //#region Hooks
  const navigate = useNavigate()
  const options = useDocumentLibraryOptions()
  //#endregion

  //#region States
  const [tab, setTab] = useState<string>(DOCUMENT_REPORT_TABS.activity)
  //#endregion

  //#region Functions
  const categories = useMemo(() => lookupOptions(options.data?.categories ?? []), [options.data])
  const statuses = options.data?.statuses
  //#endregion

  //#region Render
  return (
    <Stack gap={6}>
      <PageHeader
        id="txtPageTitle"
        title={PAGE_TITLE}
        actions={<Button id="btnBackToDocumentLibrary" variant="outline" startIcon={<Icon as={ArrowLeft} />} onClick={() => { void navigate('/document-library') }}>Back</Button>}
      />
      <Show when={options.error}>
        <Alert tone="danger" title={PAGE_TITLE}>{errorMessage(options.error)}</Alert>
      </Show>
      <Tabs id={TABS_ID} items={REPORT_TABS} value={tab} onChange={setTab} />
      <Show when={tab === DOCUMENT_REPORT_TABS.activity}>
        <TabPanel tabsId={TABS_ID} tabKey={DOCUMENT_REPORT_TABS.activity} tabId="tabDocumentActivity">
          <DocumentActivityReport pageTitle={PAGE_TITLE} categories={categories} statuses={statuses} />
        </TabPanel>
      </Show>
      <Show when={tab === DOCUMENT_REPORT_TABS.expiring}>
        <TabPanel tabsId={TABS_ID} tabKey={DOCUMENT_REPORT_TABS.expiring} tabId="tabExpiringSoon">
          <ExpiringDocumentsReport pageTitle={PAGE_TITLE} categories={categories} statuses={statuses} />
        </TabPanel>
      </Show>
    </Stack>
  )
  //#endregion
}
