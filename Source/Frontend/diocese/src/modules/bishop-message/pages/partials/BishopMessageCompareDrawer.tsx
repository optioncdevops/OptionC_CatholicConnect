import { useMemo, useState } from 'react'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { Row, Show, Stack, Text } from '@app/components/layout'
import { Alert, Badge, Button, DiffText, Modal, RichTextView, SecondaryCard, Spinner, TabPanel, Tabs } from '@app/components/ui'
import { formatUtcDateTime } from '@app/utilities/dateFormat'
import { sanitizeHtml } from '@app/utilities/sanitizeHtml'
import { useBishopMessageVersion } from '../../hooks/useBishopMessage'
import type { BishopMessageVersionRow } from '../../types/BishopMessage.types'
import { compareBishopMessages } from '../../utils/bishopMessageUtils'

export interface BishopMessageCompareDrawerProps {
  /** The version to compare with the one before it, or undefined when the drawer is closed. */
  row: BishopMessageVersionRow | undefined
  onClose: () => void
}

/**
 * Compares a saved version with the version before it in a side drawer: a compact summary counted from the real difference, then every paragraph with the added words on a
 * green ground and the removed words struck through on a red one. The first version is compared with an empty message, so all of its text shows as added.
 */
export function BishopMessageCompareDrawer({ row, onClose }: BishopMessageCompareDrawerProps) {
  //#region States
  const [tab, setTab] = useState<'changes' | 'previous' | 'updated'>('changes')
  //#endregion

  //#region Hooks
  const selected = useBishopMessageVersion(row?.versionNo)
  const previousNo = selected.data?.previousVersionNo ?? undefined
  const previous = useBishopMessageVersion(previousNo)
  const diff = useMemo(
    () => (selected.data && (previousNo === undefined || previous.data) ? compareBishopMessages(previous.data?.message ?? '', selected.data.message) : undefined),
    [selected.data, previous.data, previousNo],
  )
  //#endregion

  //#region Render
  if (row === undefined) return null
  const loading = selected.isLoading || (previousNo !== undefined && previous.isLoading)
  const failure = selected.error ?? previous.error
  const summary = diff?.summary
  return (
    <Modal
      id="dlgBishopMessageCompare"
      open
      onClose={onClose}
      title={`Compare Version ${String(row.versionNo)}`}
      description={previousNo === undefined ? 'The first saved version, compared with an empty message.' : `Version ${String(previousNo)} to Version ${String(row.versionNo)}, saved ${formatUtcDateTime(row.updatedOn)} by ${row.updatedByName}.`}
      placement="right"
      size="xl"
      footer={<Button id="btnCloseBishopMessageCompare" variant="outline" onClick={onClose}>Close</Button>}
    >
      <Show when={loading}><Spinner /></Show>
      <Show when={failure}><Alert tone="danger" title="Compare">{errorMessage(failure)}</Alert></Show>
      <Show when={diff}>
        <Stack gap={4}>
          <Row gap={2} wrap>
            <Show when={(summary?.wordsAdded ?? 0) > 0}><Badge tone="success">{`${String(summary?.wordsAdded ?? 0)} Words Added`}</Badge></Show>
            <Show when={(summary?.wordsRemoved ?? 0) > 0}><Badge tone="danger">{`${String(summary?.wordsRemoved ?? 0)} Words Removed`}</Badge></Show>
            <Show when={(summary?.paragraphsUpdated ?? 0) > 0}><Badge tone="info">{`${String(summary?.paragraphsUpdated ?? 0)} Paragraphs Updated`}</Badge></Show>
            <Show when={(summary?.paragraphsAdded ?? 0) > 0}><Badge tone="success">{`${String(summary?.paragraphsAdded ?? 0)} Paragraphs Added`}</Badge></Show>
            <Show when={(summary?.paragraphsRemoved ?? 0) > 0}><Badge tone="danger">{`${String(summary?.paragraphsRemoved ?? 0)} Paragraphs Removed`}</Badge></Show>
            <Show when={summary?.formattingOnly}><Badge tone="warning">Formatting Updated</Badge></Show>
            <Show when={summary !== undefined && summary.wordsAdded + summary.wordsRemoved + summary.paragraphsUpdated + summary.paragraphsAdded + summary.paragraphsRemoved === 0 && !summary.formattingOnly}><Badge tone="neutral">No Differences Found</Badge></Show>
          </Row>
          <Tabs
            id="tabsBishopMessageCompare"
            value={tab}
            onChange={setTab}
            items={[{ key: 'changes', id: 'tabCompareChanges', label: 'Changes' }, { key: 'previous', id: 'tabComparePrevious', label: previousNo === undefined ? 'Previous (None)' : `Previous (v${String(previousNo)})` }, { key: 'updated', id: 'tabCompareUpdated', label: `Updated (v${String(row.versionNo)})` }]}
          />
          <Show when={tab === 'changes'}>
            <TabPanel tabsId="tabsBishopMessageCompare" tabKey="changes" tabId="tabCompareChanges">
              <SecondaryCard title="Changes">
                <Stack gap={3}>
                  <Row gap={2}><Badge tone="success">Added</Badge><Badge tone="danger">Removed</Badge></Row>
                  {diff?.rows.map((paragraph, index) => <DiffText key={index} segments={paragraph.segments} />)}
                </Stack>
              </SecondaryCard>
            </TabPanel>
          </Show>
          <Show when={tab === 'previous'}>
            <TabPanel tabsId="tabsBishopMessageCompare" tabKey="previous" tabId="tabComparePrevious">
              <SecondaryCard title="Previous Version">
                <RichTextView id="txtComparePrevious" value={sanitizeHtml(previous.data?.message ?? '')} emptyText="There is no earlier version." />
              </SecondaryCard>
            </TabPanel>
          </Show>
          <Show when={tab === 'updated'}>
            <TabPanel tabsId="tabsBishopMessageCompare" tabKey="updated" tabId="tabCompareUpdated">
              <SecondaryCard title="Updated Version">
                <RichTextView id="txtCompareUpdated" value={sanitizeHtml(selected.data?.message ?? '')} emptyText="This version has no text." />
              </SecondaryCard>
            </TabPanel>
          </Show>
          <Text tone="subtle">The comparison reads the text; a formatting-only change is reported above.</Text>
        </Stack>
      </Show>
    </Modal>
  )
  //#endregion
}
