import { useEffect, useState, type ReactNode } from 'react'
import { Eye, FileText, Pencil } from '@app/components/icons/fontAwesome'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { Grid, Row, Show, Stack } from '@app/components/layout'
import { Alert, Badge, Button, ButtonNavbar, DiffText, Icon, Modal, RichTextView, SecondaryCard, Spinner } from '@app/components/ui'
import { formatUtcInstantInZone } from '@app/utilities/timeZone'
import { sanitizeHtml } from '@app/utilities/sanitizeHtml'
import { useBishopMessageVersion } from '../../hooks/useBishopMessage'
import type { BishopMessageVersionRow } from '../../types/BishopMessage.types'
import type { BishopMessageDiff } from '../../types/BishopMessage.types'
import { compareBishopMessages } from '../../utils/bishopMessageDiff'

export interface BishopMessageCompareDrawerProps {
  /** The version to compare with the one before it, or undefined when the drawer is closed. */
  row: BishopMessageVersionRow | undefined
  /** The time zone of the diocese the dates are shown in (null: the browser's). */
  timeZoneId: string | null | undefined
  onClose: () => void
}

/**
 * Compares a saved version with the version before it in a centred popup: a compact summary counted from the real difference, then every paragraph with the added words on a
 * green ground and the removed words struck through on a red one. The first version is compared with an empty message, so all of its text shows as added.
 */
export function BishopMessageCompareDrawer({ row, timeZoneId, onClose }: BishopMessageCompareDrawerProps) {
  //#region States
  const [tab, setTab] = useState<'changes' | 'previous' | 'updated'>('changes')
  //#endregion

  //#region Hooks
  const selected = useBishopMessageVersion(row?.versionNo)
  const previousNo = selected.data?.previousVersionNo ?? undefined
  const previous = useBishopMessageVersion(previousNo)
  const oldText = previousNo === undefined ? '' : previous.data?.message
  const newText = selected.data?.message
  const inputsReady = newText !== undefined && oldText !== undefined
  const [computed, setComputed] = useState<{ oldText: string; newText: string; diff: BishopMessageDiff }>()
  // The comparison is bounded by MAX_DIFF_CELLS, so it takes a few milliseconds and needs no Web Worker; it still runs after the drawer has painted, and a result for versions the
  // person has already left is dropped (the cleanup cancels the pending run, and the stored result is used only for the texts on screen).
  useEffect(() => {
    if (oldText === undefined || newText === undefined) return undefined
    const timer = setTimeout(() => { setComputed({ oldText, newText, diff: compareBishopMessages(oldText, newText) }) }, 0)
    return () => { clearTimeout(timer) }
  }, [oldText, newText])
  const diff = computed !== undefined && computed.oldText === oldText && computed.newText === newText ? computed.diff : undefined
  //#endregion

  //#region Render
  if (row === undefined) return null
  const loading = selected.isLoading || (previousNo !== undefined && previous.isLoading) || (inputsReady && diff === undefined)
  const failure = selected.error ?? previous.error
  const summary = diff?.summary
  const tabs: { key: 'changes' | 'previous' | 'updated'; id: string; label: string; icon: ReactNode }[] = [
    { key: 'changes', id: 'tabCompareChanges', label: 'Changes', icon: <Icon as={Pencil} /> },
    { key: 'previous', id: 'tabComparePrevious', label: previousNo === undefined ? 'Previous (None)' : `Previous (v${String(previousNo)})`, icon: <Icon as={FileText} /> },
    { key: 'updated', id: 'tabCompareUpdated', label: `Updated (v${String(row.versionNo)})`, icon: <Icon as={Eye} /> },
  ]
  return (
    <Modal
      id="dlgBishopMessageCompare"
      open
      onClose={onClose}
      title={`Compare Version ${String(row.versionNo)}`}
      description={previousNo === undefined ? 'The first saved version, compared with an empty message.' : `Version ${String(previousNo)} to Version ${String(row.versionNo)}, saved ${formatUtcInstantInZone(row.updatedOn, timeZoneId)} by ${row.updatedByName}.`}
      size="2xl"
      footer={<Button id="btnCloseBishopMessageCompare" variant="outline" onClick={onClose}>Close</Button>}
    >
      <Show when={loading}><Spinner /></Show>
      <Show when={failure}><Alert tone="danger" title="Compare">{errorMessage(failure)}</Alert></Show>
      <Show when={diff}>
        <Stack gap={4}>
          <Show when={diff?.approximate}><Alert tone="info" title="Compare">Very large change: shown as replaced paragraphs.</Alert></Show>
          <Row gap={2} wrap>
            <Show when={(summary?.wordsAdded ?? 0) > 0}><Badge tone="success">{`${String(summary?.wordsAdded ?? 0)} ${(summary?.wordsAdded ?? 0) === 1 ? 'Word' : 'Words'} Added`}</Badge></Show>
            <Show when={(summary?.wordsRemoved ?? 0) > 0}><Badge tone="danger">{`${String(summary?.wordsRemoved ?? 0)} ${(summary?.wordsRemoved ?? 0) === 1 ? 'Word' : 'Words'} Removed`}</Badge></Show>
            <Show when={(summary?.paragraphsUpdated ?? 0) > 0}><Badge tone="info">{`${String(summary?.paragraphsUpdated ?? 0)} ${(summary?.paragraphsUpdated ?? 0) === 1 ? 'Paragraph' : 'Paragraphs'} Updated`}</Badge></Show>
            <Show when={(summary?.paragraphsAdded ?? 0) > 0}><Badge tone="success">{`${String(summary?.paragraphsAdded ?? 0)} ${(summary?.paragraphsAdded ?? 0) === 1 ? 'Paragraph' : 'Paragraphs'} Added`}</Badge></Show>
            <Show when={(summary?.paragraphsRemoved ?? 0) > 0}><Badge tone="danger">{`${String(summary?.paragraphsRemoved ?? 0)} ${(summary?.paragraphsRemoved ?? 0) === 1 ? 'Paragraph' : 'Paragraphs'} Removed`}</Badge></Show>
            <Show when={summary?.formattingOnly}><Badge tone="warning">Formatting Updated</Badge></Show>
            <Show when={summary !== undefined && summary.wordsAdded + summary.wordsRemoved + summary.paragraphsUpdated + summary.paragraphsAdded + summary.paragraphsRemoved === 0 && !summary.formattingOnly}><Badge tone="neutral">No Differences Found</Badge></Show>
          </Row>
          <ButtonNavbar id="navBishopMessageCompare" ariaLabel="Choose View" items={tabs} value={tab} onChange={setTab} />
          <Show when={tab === 'changes'}>
              <Grid cols={2} gap={4}>
                <SecondaryCard title="Removed">
                  <Stack gap={3}>
                    {diff?.rows.map((paragraph, index) => <DiffText key={index} segments={paragraph.segments.filter((segment) => segment.kind !== 'added')} />)}
                  </Stack>
                </SecondaryCard>
                <SecondaryCard title="Added">
                  <Stack gap={3}>
                    {diff?.rows.map((paragraph, index) => <DiffText key={index} segments={paragraph.segments.filter((segment) => segment.kind !== 'removed')} />)}
                  </Stack>
                </SecondaryCard>
              </Grid>
          </Show>
          <Show when={tab === 'previous'}>
              <SecondaryCard title="Previous Version">
                <RichTextView id="txtComparePrevious" value={sanitizeHtml(previous.data?.message ?? '')} emptyText="There is no earlier version." />
              </SecondaryCard>
          </Show>
          <Show when={tab === 'updated'}>
              <SecondaryCard title="Updated Version">
                <RichTextView id="txtCompareUpdated" value={sanitizeHtml(selected.data?.message ?? '')} emptyText="This version has no text." />
              </SecondaryCard>
          </Show>
        </Stack>
      </Show>
    </Modal>
  )
  //#endregion
}
