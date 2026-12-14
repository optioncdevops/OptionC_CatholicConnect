import { BookMarked, Download, ExternalLink, Eye, FilePen } from '@app/components/icons/fontAwesome'
import { Grid, Row, Show, Stack, Text } from '@app/components/layout'
import { Badge, Button, Icon, IconButton, PrimaryCard, TertiaryCard } from '@app/components/ui'
import { idToText } from '@app/utilities/valueConvert'
import type { CenterDocument } from '../../types/DocumentCenter.types'
import { documentActions, saveToggleLabel } from '../../utils/documentCenterUtils'

export interface QuickAccessCardProps {
  /** The featured documents (at most 4). */
  documents: readonly CenterDocument[]
  /** The document being downloaded, whose Download button waits. */
  downloadingId: number | undefined
  /** The document being saved or unsaved, whose Save button waits. */
  savingId: number | undefined
  onPreview: (document: CenterDocument) => void
  onDownload: (document: CenterDocument) => void
  onOpen: (document: CenterDocument) => void
  /** Opens an Online Form document to fill. */
  onFill: (document: CenterDocument) => void
  /** Saves the document, or unsaves a saved one. */
  onToggleSave: (document: CenterDocument) => void
}

/**
 * Quick Access: the parish's featured documents as tiles (title, category, tag) with the actions their access mode allows and the Save toggle. Not drawn when there
 * is none.
 */
export function QuickAccessCard({ documents, downloadingId, savingId, onPreview, onDownload, onOpen, onFill, onToggleSave }: QuickAccessCardProps) {
  //#region Render
  if (documents.length === 0) return null
  return (
    <PrimaryCard id="cardQuickAccess" title="Quick Access">
      <Grid cols={4} gap={3}>
        {documents.map((document) => {
          const key = idToText(document.id)
          const can = documentActions(document)
          return (
            <TertiaryCard key={document.id} id={`cardFeaturedDocument${key}`} title={document.title} description={document.categoryName} actions={
              <IconButton
                id={`ibtnSaveFeatured${key}`}
                label={saveToggleLabel(document)}
                icon={<Icon as={BookMarked} />}
                tone={document.isSaved ? 'primary' : 'neutral'}
                size="sm"
                aria-pressed={document.isSaved}
                disabled={savingId === document.id}
                onClick={() => { onToggleSave(document) }}
              />
            }>
              <Stack gap={3}>
                <Show when={document.tagText || document.isPersonalised}>
                  <Row gap={2}>
                    <Show when={document.tagText}><Badge tone="gold">{document.tagText}</Badge></Show>
                    <Show when={document.isPersonalised}><Badge tone="info">Personalized</Badge></Show>
                  </Row>
                </Show>
                <Show when={document.description}>
                  <Text tone="muted">{document.description}</Text>
                </Show>
                <Row gap={2} wrap>
                  <Show when={can.preview}>
                    <Button id={`btnPreviewFeatured${key}`} size="sm" variant="outline" startIcon={<Icon as={Eye} />} onClick={() => { onPreview(document) }}>Preview</Button>
                  </Show>
                  <Show when={can.download}>
                    <Button id={`btnDownloadFeatured${key}`} size="sm" variant="outline" startIcon={<Icon as={Download} />} loading={downloadingId === document.id} onClick={() => { onDownload(document) }}>Download</Button>
                  </Show>
                  <Show when={can.open}>
                    <Button id={`btnOpenFeatured${key}`} size="sm" variant="outline" startIcon={<Icon as={ExternalLink} />} onClick={() => { onOpen(document) }}>Open</Button>
                  </Show>
                  <Show when={can.fill}>
                    <Button id={`btnFillForm${key}`} size="sm" variant="outline" startIcon={<Icon as={FilePen} />} onClick={() => { onFill(document) }}>Fill Form</Button>
                  </Show>
                </Row>
              </Stack>
            </TertiaryCard>
          )
        })}
      </Grid>
    </PrimaryCard>
  )
  //#endregion
}
