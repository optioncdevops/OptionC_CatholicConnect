import { ArrowLeft, ExternalLink, Pencil } from '@app/components/icons/fontAwesome'
import { Navigate, useLocation, useNavigate } from 'react-router-dom'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { PagePanel, PageHeader, Row, Show, Stack, Text } from '@app/components/layout'
import { Alert, Badge, Button, Icon, PageSpinner, RichTextView, SecondaryCard } from '@app/components/ui'
import { useFeatureAccess } from '@app/hooks/useFeatureAccess'
import { formatClockTime, formatDate } from '@app/utilities/dateFormat'
import { openInNewTab } from '@app/utilities/openInNewTab'
import { joinFilled } from '@app/utilities/valueConvert'
import { NewsAttachmentsCard } from '../components/NewsAttachmentsCard'
import { NewsGalleryCard } from '../components/NewsGalleryCard'
import { NewsBannerTile } from '../components/NewsImageTile'
import { useNewsItem } from '../hooks/useNews'
import { filesOfKind, newsIdFromState, newsStatusName, newsStatusTone, newsTypeName } from '../utils/newsUtils'
import { NEWS_FILE_KIND } from '../validators/News.validator'

const PAGE_TITLE = 'News'

/**
 * One news item read only (`/view-news`, the id in `location.state`): the banner, the title, the date line, the author, the category, the short description,
 * the rich text, the video and source links, the gallery, the attachments (downloaded through the API) and the tags. Edit only where the API says `isEditable`.
 */
export default function NewsViewPage() {
  //#region Hooks
  const navigate = useNavigate()
  const { state } = useLocation()
  const id = newsIdFromState(state)
  const access = useFeatureAccess('/news')
  const news = useNewsItem(id)
  //#endregion

  //#region Render
  if (id === undefined) return <Navigate to="/news" replace />
  if (news.isLoading) return <PageSpinner />
  if (news.error || !news.data) return <Alert tone="danger" title={PAGE_TITLE}>{errorMessage(news.error)}</Alert>
  const { item, tags, files } = news.data
  const images = filesOfKind(files, NEWS_FILE_KIND.image)
  const attachments = filesOfKind(files, NEWS_FILE_KIND.attachment)

  return (
    <Stack gap={6}>
      <PageHeader
        id="txtPageTitle"
        title={PAGE_TITLE}
        actions={
          <Row gap={2}>
            <Show when={access.canWrite && item.isEditable}>
              <Button id="btnEditNews" startIcon={<Icon as={Pencil} />} onClick={() => { void navigate('/edit-news', { state: { id: item.id } }) }}>Edit</Button>
            </Show>
            <Button id="btnBackToNews" variant="outline" startIcon={<Icon as={ArrowLeft} />} onClick={() => { void navigate('/news') }}>Back</Button>
          </Row>
        }
      />
      <PagePanel>
        <Show when={item.hasBanner}>
          <NewsBannerTile newsId={item.id} name={item.bannerOriginalName ?? item.title} />
        </Show>
        <SecondaryCard id="sectionNewsView" title={item.title} description={joinFilled([formatDate(item.newsDate), formatClockTime(item.newsTime), item.author ? `By ${item.author}` : null], ' | ')}>
          <Stack gap={4}>
            <Row gap={2} wrap>
              <Badge tone="primary">{item.categoryName}</Badge>
              <Badge tone="neutral">{newsTypeName(item.newsType)}</Badge>
              <Show when={item.isDiocese}><Badge tone="info">Diocese</Badge></Show>
              <Show when={item.isFeatured}><Badge tone="gold">Featured</Badge></Show>
              <Show when={item.isEditable}><Badge tone={newsStatusTone(item.status)} dot>{newsStatusName(item.status)}</Badge></Show>
            </Row>
            <Text id="txtNewsShortDescription" size="md" weight="semibold" breakWords>{item.shortDescription}</Text>
            <RichTextView id="txtNewsDescription" value={item.description} />
            <Row gap={2} wrap>
              <Show when={item.videoUrl}>
                <Button id="btnOpenNewsVideo" variant="outline" startIcon={<Icon as={ExternalLink} />} onClick={() => { openInNewTab(item.videoUrl ?? '') }}>Open Video</Button>
              </Show>
              <Show when={item.sourceUrl}>
                <Button id="btnOpenNewsSource" variant="outline" startIcon={<Icon as={ExternalLink} />} onClick={() => { openInNewTab(item.sourceUrl ?? '') }}>Open Source</Button>
              </Show>
            </Row>
            <Show when={tags.length > 0}>
              <Row gap={2} wrap>
                <Text as="span" tone="muted">Tags:</Text>
                {tags.map((tag) => <Badge key={tag} tone="neutral">{tag}</Badge>)}
              </Row>
            </Show>
          </Stack>
        </SecondaryCard>
        <Show when={images.length > 0}>
          <NewsGalleryCard newsId={item.id} images={images} canWrite={false} pageTitle={PAGE_TITLE} level="secondary" />
        </Show>
        <Show when={attachments.length > 0}>
          <NewsAttachmentsCard newsId={item.id} attachments={attachments} canWrite={false} pageTitle={PAGE_TITLE} level="secondary" />
        </Show>
      </PagePanel>
    </Stack>
  )
  //#endregion
}
