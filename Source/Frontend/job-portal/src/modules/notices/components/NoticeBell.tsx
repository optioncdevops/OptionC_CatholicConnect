import { Bell } from '@app/components/icons/fontAwesome'
import { useNavigate } from 'react-router-dom'
import { Icon, IconButton } from '@app/components/ui'
import { useUnreadNoticeCount } from '../hooks/useNotices'
import { NOTICE_PATHS } from '../utils/noticeUtils'

/**
 * The Notices button of the top bar (PHASE.md JP5 F6): a bell with the unread count ("99+" above 99, drawn by the shared `IconButton`), read every 60 seconds
 * while the tab is visible and when the window gets the focus; it opens Notices. The router passes it to the layout's `headerActions` slot (no shared change).
 */
export function NoticeBell() {
  //#region Hooks
  const navigate = useNavigate()
  const { data: count } = useUnreadNoticeCount()
  //#endregion

  //#region Render
  return <IconButton id="ibtnNotices" label={(count ?? 0) > 0 ? `Notices, ${String(count)} Unread` : "Notices"} icon={<Icon as={Bell} size="md" />} badge={count ?? 0} tooltipSide="left" onClick={() => { void navigate(NOTICE_PATHS.list) }} />
  //#endregion
}
