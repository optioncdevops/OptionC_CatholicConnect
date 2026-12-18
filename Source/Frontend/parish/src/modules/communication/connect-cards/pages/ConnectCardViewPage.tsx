import { ArrowLeft, ExternalLink, HandHeart } from '@app/components/icons/fontAwesome'
import { Navigate, useLocation, useNavigate } from 'react-router-dom'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { Grid, PageHeader, PagePanel, Show, Stack, Text } from '@app/components/layout'
import { Alert, Button, SecondaryCard, Icon, PageSpinner, RichTextView } from '@app/components/ui'
import { useFeatureAccess } from '@app/hooks/useFeatureAccess'
import { formatDate } from '@app/utilities/dateFormat'
import { useConnectCard } from '../hooks/useConnectCards'
import { connectCardIdFromState, isVolunteerCard } from '../utils/connectCardUtils'
import { BackgroundTile, GalleryTile } from './partials/CardImageTile'

const PAGE_TITLE = 'Connect Card'

/** One connect card read only (legacy `view-connect-card`): the background, the text, the link and the gallery; the id in `location.state`. A card whose name says volunteer also opens the Ministries tab of the Community Directory, for a role that may read it. */
export default function ConnectCardViewPage() {
  //#region Hooks
  const navigate = useNavigate()
  const { state } = useLocation()
  const id = connectCardIdFromState(state)
  const card = useConnectCard(id)
  const directory = useFeatureAccess('/community-directory')
  //#endregion

  //#region Render
  if (id === undefined) return <Navigate to="/connect-cards" replace />
  if (card.isLoading) return <PageSpinner />
  if (card.error || !card.data) return <Alert tone="danger" title={PAGE_TITLE}>{errorMessage(card.error)}</Alert>
  const data = card.data

  return (
    <Stack gap={6}>
      <PageHeader
        id="txtPageTitle"
        title={data.name}
        description={`${data.typeName}, ${formatDate(data.dateFrom)} - ${formatDate(data.dateTo)}`}
        actions={<Button id="btnBackToConnectCards" variant="outline" startIcon={<Icon as={ArrowLeft} />} onClick={() => { void navigate('/connect-cards') }}>Back</Button>}
      />
      <PagePanel>
        <Show when={data.hasBackground}>
          <BackgroundTile cardId={data.id} name={data.backgroundOriginalName ?? data.name} />
        </Show>
        <SecondaryCard title="Card">
          <Stack gap={3}>
            <Text id="txtCardShowTo" tone="muted">{`Show To: ${data.audiences.map((role) => role.name).join(', ') || '-'}`}</Text>
            <Show when={data.content}>
              <RichTextView id="txtCardContent" value={data.content} />
            </Show>
            <Show when={data.footer}>
              <Text id="txtCardFooter" tone="muted">{data.footer}</Text>
            </Show>
            <Show when={data.link}>
              <Text id="txtCardLink">{data.link}</Text>
              <Button id="btnOpenCardLink" variant="outline" startIcon={<Icon as={ExternalLink} />} onClick={() => { window.open(data.link ?? '', '_blank', 'noopener,noreferrer') }}>Open Link</Button>
            </Show>
            <Show when={isVolunteerCard(data) && directory.canRead}>
              <Text id="txtCardVolunteer">Choose a ministry and press I'm Interested; its leader gets your message.</Text>
              <Button id="btnOpenMinistries" variant="outline" startIcon={<Icon as={HandHeart} />} onClick={() => { void navigate('/community-directory', { state: { tab: 'ministries' } }) }}>View Ministries</Button>
            </Show>
          </Stack>
        </SecondaryCard>
        <Show when={data.images.length > 0}>
          <SecondaryCard title="Gallery">
            <Grid cols={3}>
              {data.images.map((image) => <GalleryTile key={image.id} cardId={data.id} imageId={image.id} name={image.originalFileName} />)}
            </Grid>
          </SecondaryCard>
        </Show>
        <Show when={!data.content && !data.link && data.images.length === 0 && !data.hasBackground}>
          <Text id="txtCardEmpty" tone="muted">{`${PAGE_TITLE} has no content yet.`}</Text>
        </Show>
      </PagePanel>
    </Stack>
  )
  //#endregion
}