import { errorMessage } from '@app/api/unwrapEnvelope'
import { Grid, Row, Show, Stack, Text } from '@app/components/layout'
import { Alert, Badge, Button, Modal, RichTextView, SecondaryCard, Spinner } from '@app/components/ui'
import { formatUtcInstantInZone } from '@app/utilities/timeZone'
import { sanitizeHtml } from '@app/utilities/sanitizeHtml'
import { useBishopMessageVersion } from '../../hooks/useBishopMessage'
import { BISHOP_MESSAGE_CHANGE } from '../../utils/bishopMessageUtils'

export interface BishopMessageVersionDrawerProps {
  /** The version to show, or undefined when the drawer is closed. */
  versionNo: number | undefined
  /** The time zone of the diocese the dates are shown in (null: the browser's). */
  timeZoneId: string | null | undefined
  onClose: () => void
}

/**
 * The read-only view of one saved version in a side drawer: who saved it and when, then the complete message with its formatting. Nothing in it can be edited, and the
 * text is sanitised again before it is drawn.
 */
export function BishopMessageVersionDrawer({ versionNo, timeZoneId, onClose }: BishopMessageVersionDrawerProps) {
  //#region Hooks
  const version = useBishopMessageVersion(versionNo)
  //#endregion

  //#region Render
  if (versionNo === undefined) return null
  return (
    <Modal
      id="dlgBishopMessageVersion"
      open
      onClose={onClose}
      title={`Version ${String(versionNo)}`}
      description="A saved copy of the Bishop's message. It is read only."
      placement="right"
      size="lg"
      footer={<Button id="btnCloseBishopMessageVersion" variant="outline" onClick={onClose}>Close</Button>}
    >
      <Show when={version.isLoading}><Spinner /></Show>
      <Show when={version.error}><Alert tone="danger" title="Version">{errorMessage(version.error)}</Alert></Show>
      <Show when={version.data}>
        <Stack gap={4}>
          <SecondaryCard title="Version Details">
            <Grid cols={2} gap={4}>
              <Stack gap={1}>
                <Text tone="subtle">Saved On</Text>
                <Text id="txtVersionSavedOn" weight="semibold">{formatUtcInstantInZone(version.data?.updatedOn, timeZoneId)}</Text>
              </Stack>
              <Stack gap={1}>
                <Text tone="subtle">Saved By</Text>
                <Text id="txtVersionSavedBy" weight="semibold">{version.data?.updatedByName ?? '-'}</Text>
              </Stack>
              <Stack gap={1}>
                <Text tone="subtle">Status</Text>
                <Row gap={2}>
                  <Show when={version.data?.changeType === BISHOP_MESSAGE_CHANGE.created}><Badge tone="success">Created</Badge></Show>
                  <Show when={version.data?.changeType === BISHOP_MESSAGE_CHANGE.updated}><Badge tone="primary">Updated</Badge></Show>
                  <Show when={version.data?.changeType === BISHOP_MESSAGE_CHANGE.restored}><Badge tone="info">{`Restored From v${String(version.data?.restoredFromVersionNo ?? 0)}`}</Badge></Show>
                  <Show when={version.data?.isCurrent}><Badge tone="success">Current</Badge></Show>
                </Row>
              </Stack>
              <Stack gap={1}>
                <Text tone="subtle">Change Summary</Text>
                <Text id="txtVersionSummary" weight="semibold">{version.data?.changeSummary ?? '-'}</Text>
              </Stack>
            </Grid>
          </SecondaryCard>
          <SecondaryCard title="Message">
            <RichTextView id="txtVersionMessage" value={sanitizeHtml(version.data?.message ?? '')} emptyText="This version has no text." />
          </SecondaryCard>
        </Stack>
      </Show>
    </Modal>
  )
  //#endregion
}
