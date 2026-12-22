import { ArrowLeft, Clock, Eye, ExternalLink, Globe, Pencil, Tag, UserRound } from '@app/components/icons/fontAwesome'
import { Navigate, useLocation, useNavigate } from 'react-router-dom'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { Fact, Grid, PageHeader, Row, Show, Stack, Text } from '@app/components/layout'
import { Alert, Badge, Button, CollapsibleCard, Icon, IconFact, PageSpinner, ProgressRing, RecordHero, RecordSection, RichTextView } from '@app/components/ui'
import { useFeatureAccess } from '@app/hooks/useFeatureAccess'
import { formatDate, formatDateTime, toInputTime } from '@app/utilities/dateFormat'
import { openInNewTab } from '@app/utilities/openInNewTab'
import { joinFilled } from '@app/utilities/valueConvert'
import { NewsAttachmentsCard } from '../components/NewsAttachmentsCard'
import { NewsGalleryCard } from '../components/NewsGalleryCard'
import { NewsBannerTile } from '../components/NewsImageTile'
import { useNewsItem } from '../hooks/useNews'
import { filesOfKind, newsIdFromState, newsReach, newsStatusName, newsStatusTone, newsTypeName } from '../utils/newsUtils'
import { NEWS_FILE_KIND } from '../validators/News.validator'

const PAGE_TITLE = 'News'

/**
 * One news item read only (`/view-news`, the id in `location.state`), in the Communication view layout: the banner, the hero (date tile, status, category, type,
 * title, short description, date, author and category facts, the rich text, the video and source links, the tags), then the publishing window and the audience,
 * the viewed share, the gallery and the attachments (downloaded through the API). Edit only where the API says `isEditable`.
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
  const { item, parishes, roles, tags, files } = news.data
  const images = filesOfKind(files, NEWS_FILE_KIND.image)
  const attachments = filesOfKind(files, NEWS_FILE_KIND.attachment)
  const reach = newsReach(item)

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
      <Show when={item.hasBanner}>
        <NewsBannerTile newsId={item.id} name={item.bannerOriginalName ?? item.title} />
      </Show>
      <RecordHero
        id="sectionNewsView"
        date={item.newsDate}
        badges={
          <>
            <Show when={item.isEditable}><Badge tone={newsStatusTone(item.status)} dot>{newsStatusName(item.status)}</Badge></Show>
            <Badge tone="primary">{item.categoryName}</Badge>
            <Badge tone="neutral">{newsTypeName(item.newsType)}</Badge>
            <Show when={item.isFeatured}><Badge tone="gold">Featured</Badge></Show>
          </>
        }
        title={item.title}
        subtitle={item.shortDescription}
        facts={
          <>
            <IconFact id="txtNewsDate" icon={Clock} label="Date" value={formatDate(item.newsDate)} hint={toInputTime(item.newsTime)} />
            <IconFact id="txtNewsAuthor" icon={UserRound} label="Author" value={item.author} />
            <IconFact id="txtNewsCategory" icon={Tag} label="Category" value={item.categoryName} />
          </>
        }
      >
        <RecordSection id="sectionNewsAbout" title="About The News">
          <RichTextView id="txtNewsDescription" value={item.description} />
        </RecordSection>
        <Show when={item.videoUrl || item.sourceUrl}>
          <Row gap={2} wrap>
            <Show when={item.videoUrl}>
              <Button id="btnOpenNewsVideo" variant="outline" startIcon={<Icon as={ExternalLink} />} onClick={() => { openInNewTab(item.videoUrl ?? '') }}>Open Video</Button>
            </Show>
            <Show when={item.sourceUrl}>
              <Button id="btnOpenNewsSource" variant="outline" startIcon={<Icon as={ExternalLink} />} onClick={() => { openInNewTab(item.sourceUrl ?? '') }}>Open Source</Button>
            </Show>
          </Row>
        </Show>
        <Show when={tags.length > 0}>
          <Row gap={2} wrap>
            <Text as="span" tone="muted">Tags:</Text>
            {tags.map((tag) => <Badge key={tag} tone="neutral">{tag}</Badge>)}
          </Row>
        </Show>
      </RecordHero>
      <CollapsibleCard id="sectionNewsAudienceView" icon={Globe} title="Publishing And Audience">
        <Grid cols={4}>
          <Fact id="txtNewsPublishAt" label="Published At" value={formatDateTime(item.publishAt)} />
          <Fact id="txtNewsExpiresAt" label="Expires At" value={item.expiresAt ? formatDateTime(item.expiresAt) : 'No Expiration'} />
          <Fact id="txtNewsParishes" label="Parishes" value={item.allParishes ? 'All Parishes' : joinFilled(parishes.map((parish) => parish.name))} />
          <Fact id="txtNewsRoles" label="Roles" value={roles.length === 0 ? 'Every Role' : joinFilled(roles.map((role) => role.name))} />
        </Grid>
      </CollapsibleCard>
      <Show when={reach}>
        <CollapsibleCard id="sectionNewsReach" icon={Eye} title="Viewed">
          <Row gap={6}>
            <ProgressRing value={reach?.viewed ?? 0} max={reach?.audience ?? 0} size={112} label={`${String(reach?.percent ?? 0)}%`} name="Viewed Users" />
            <Stack gap={1}>
              <Text id="txtNewsViewedCount" size="lg" weight="semibold">{`${String(reach?.viewed ?? 0)} Of ${String(reach?.audience ?? 0)} Users`}</Text>
              <Text id="txtNewsViewedPercent" tone="muted">{`${String(reach?.percent ?? 0)}% Viewed, ${String((reach?.audience ?? 0) - (reach?.viewed ?? 0))} Not Viewed Yet`}</Text>
            </Stack>
          </Row>
        </CollapsibleCard>
      </Show>
      <Show when={images.length > 0}>
        <NewsGalleryCard newsId={item.id} images={images} canWrite={false} pageTitle={PAGE_TITLE} />
      </Show>
      <Show when={attachments.length > 0}>
        <NewsAttachmentsCard newsId={item.id} attachments={attachments} canWrite={false} pageTitle={PAGE_TITLE} />
      </Show>
    </Stack>
  )
  //#endregion
}
