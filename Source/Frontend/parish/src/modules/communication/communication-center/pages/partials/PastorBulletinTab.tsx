import { useState } from 'react'
import { BookOpenText, Eye, Mail, Send } from '@app/components/icons/fontAwesome'
import { Grid, Row, Stack, Text } from '@app/components/layout'
import { Button, Icon, Modal, PrimaryCard, SecondaryCard } from '@app/components/ui'
import { RowList } from '@app/components/workspace'
import { formatDate, formatLongDate } from '@app/utilities/dateFormat'
import type { BulletinIssue, PastorLetter } from '../../types/CommunicationCenter.types'
import { SAMPLE_BULLETINS, SAMPLE_PASTOR_LETTERS } from '../../utils/communicationCenterUtils'

/** Pastor letters (opened in a dialog) and the weekly bulletin with its latest issue and the earlier ones. Sample content: the Parish API has neither yet. */
export default function PastorBulletinTab({ onReply }: { onReply: () => void }) {
  //#region States
  const [letter, setLetter] = useState<PastorLetter | null>(null)
  const [bulletin, setBulletin] = useState<BulletinIssue | null>(null)
  const latest = SAMPLE_BULLETINS[0]
  //#endregion

  //#region Render
  return (
    <Stack gap={4}>
      <Grid cols={2}>
        <PrimaryCard id="cardPastorMessages" title="Pastor Messages" description="From Rev. Fr. Joseph Miller">
          <RowList
            id="rowPastorLetter"
            items={SAMPLE_PASTOR_LETTERS.map((l) => ({
              id: l.id,
              primary: l.title,
              secondary: `${formatDate(l.sentOn)}. ${l.summary}`,
              leading: <Icon as={Mail} />,
              action: <Button id={`btnReadLetter${l.id}`} size="sm" variant="outline" startIcon={<Icon as={Eye} />} onClick={() => { setLetter(l) }}>Read</Button>,
            }))}
          />
        </PrimaryCard>
        <PrimaryCard id="cardParishBulletin" title="Parish Bulletin" description="Published every Friday">
          <Stack gap={4}>
            {latest && (
              <SecondaryCard id="cardLatestBulletin" title={latest.title} description={formatDate(latest.publishedOn)} actions={<Button id="btnViewLatestBulletin" size="sm" startIcon={<Icon as={BookOpenText} />} onClick={() => { setBulletin(latest) }}>View</Button>}>
                <Stack gap={1}>
                  <Text size="sm" weight="semibold">Inside This Issue</Text>
                  {latest.inside.map((line) => <Text key={line} size="sm" tone="muted">{line}</Text>)}
                </Stack>
              </SecondaryCard>
            )}
            <RowList
              id="rowBulletin"
              items={SAMPLE_BULLETINS.slice(1).map((b) => ({
                id: b.id,
                primary: b.title,
                secondary: formatDate(b.publishedOn),
                action: <Button id={`btnViewBulletin${b.id}`} size="sm" variant="outline" startIcon={<Icon as={Eye} />} onClick={() => { setBulletin(b) }}>View</Button>,
              }))}
            />
          </Stack>
        </PrimaryCard>
      </Grid>
      <Text size="xs" tone="muted">Pastor letters and bulletins are sample content until the Parish API has them.</Text>
      <Modal
        id="dlgPastorLetter"
        open={letter !== null}
        onClose={() => { setLetter(null) }}
        title={letter?.title ?? ''}
        description={letter ? `Rev. Fr. Joseph Miller, ${formatLongDate(letter.sentOn)}` : undefined}
        size="lg"
        footer={(
          <Row justify="center">
            <Button id="btnReplyToPastor" startIcon={<Icon as={Send} />} onClick={() => { setLetter(null); onReply() }}>Reply To The Parish Office</Button>
            <Button id="btnCloseLetter" variant="outline" onClick={() => { setLetter(null) }}>Cancel</Button>
          </Row>
        )}
      >
        <Stack gap={3}>
          {letter?.paragraphs.map((p) => <Text key={p} size="md">{p}</Text>)}
          <Stack gap={0}>
            <Text weight="bold">Fr. Joseph Miller</Text>
            <Text size="sm" tone="muted">Pastor</Text>
          </Stack>
        </Stack>
      </Modal>
      <Modal id="dlgBulletin" open={bulletin !== null} onClose={() => { setBulletin(null) }} title={bulletin ? `Bulletin: ${bulletin.title}` : ''} description={bulletin ? formatLongDate(bulletin.publishedOn) : undefined} size="lg"
        footer={<Row justify="center"><Button id="btnCloseBulletin" variant="outline" onClick={() => { setBulletin(null) }}>Cancel</Button></Row>}
      >
        <Stack gap={2}>
          {bulletin && bulletin.inside.length > 0
            ? bulletin.inside.map((line) => <Text key={line}>{line}</Text>)
            : <Text tone="muted">The full bulletin of this week is available at the parish office.</Text>}
        </Stack>
      </Modal>
    </Stack>
  )
  //#endregion
}
