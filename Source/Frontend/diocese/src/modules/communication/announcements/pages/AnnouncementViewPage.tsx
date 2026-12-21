import { ArrowLeft, CalendarDays, Pencil, Users } from '@app/components/icons/fontAwesome'
import { Navigate, useLocation, useNavigate } from 'react-router-dom'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { PageHeader, Row, Show, Stack } from '@app/components/layout'
import { Alert, Button, Icon, IconFact, PageSpinner, RecordHero, RecordSection, RichTextView } from '@app/components/ui'
import { useFeatureAccess } from '@app/hooks/useFeatureAccess'
import { formatDate } from '@app/utilities/dateFormat'
import { joinFilled } from '@app/utilities/valueConvert'
import { useAnnouncement } from '../hooks/useAnnouncements'
import { ANNOUNCEMENT_PATHS, ANNOUNCEMENT_TITLE, announcementIdFromState, displayAnnouncementTitle } from '../utils/announcementUtils'

/**
 * One announcement read only (`/view-announcement`, the id in `location.state`), in the Communication view layout: the start date tile, the title (tags removed,
 * as the legacy page shows it), Post To and the dates as facts, and the text (formatted when it is HTML from the editor, with its line breaks when it was saved
 * as plain text). Edit only for a user who may write and wrote the announcement.
 */
export default function AnnouncementViewPage() {
  //#region Hooks
  const navigate = useNavigate()
  const { state } = useLocation()
  const id = announcementIdFromState(state)
  const access = useFeatureAccess(ANNOUNCEMENT_PATHS.list)
  const announcement = useAnnouncement(id)
  //#endregion

  //#region Render
  if (id === undefined) return <Navigate to={ANNOUNCEMENT_PATHS.list} replace />
  if (announcement.isLoading) return <PageSpinner />
  if (announcement.error || !announcement.data) return <Alert tone="danger" title={ANNOUNCEMENT_TITLE}>{errorMessage(announcement.error)}</Alert>
  const item = announcement.data

  return (
    <Stack gap={6}>
      <PageHeader
        id="txtPageTitle"
        title={ANNOUNCEMENT_TITLE}
        actions={
          <Row gap={2}>
            <Show when={access.canWrite && item.isAuthor}>
              <Button id="btnEditAnnouncement" startIcon={<Icon as={Pencil} />} onClick={() => { void navigate(ANNOUNCEMENT_PATHS.edit, { state: { id: item.id } }) }}>Edit</Button>
            </Show>
            <Button id="btnBackToAnnouncements" variant="outline" startIcon={<Icon as={ArrowLeft} />} onClick={() => { void navigate(ANNOUNCEMENT_PATHS.list) }}>Back</Button>
          </Row>
        }
      />
      <RecordHero
        id="sectionAnnouncementView"
        date={item.dateFrom}
        title={displayAnnouncementTitle(item.title)}
        facts={
          <>
            <IconFact id="txtViewAnnouncementPostTo" icon={Users} label="Post To" value={joinFilled(item.audiences.map((audience) => audience.name))} />
            <IconFact id="txtViewAnnouncementDateFrom" icon={CalendarDays} label="Date From" value={formatDate(item.dateFrom)} />
            <IconFact id="txtViewAnnouncementDateTo" icon={CalendarDays} label="Date To" value={formatDate(item.dateTo)} />
          </>
        }
      >
        <RecordSection id="sectionAnnouncementAbout" title="About The Announcement">
          <RichTextView id="txtViewAnnouncementContent" value={item.content} />
        </RecordSection>
      </RecordHero>
    </Stack>
  )
  //#endregion
}
