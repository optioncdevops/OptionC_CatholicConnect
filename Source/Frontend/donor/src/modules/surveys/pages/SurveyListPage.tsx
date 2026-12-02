import { useState, type ReactNode } from 'react'
import { ClipboardList, FileText, Plus } from '@app/components/icons/fontAwesome'
import { useNavigate } from 'react-router-dom'
import { PageHeader, Show, Stack, PagePanel } from '@app/components/layout'
import { Button, ButtonNavbar, Icon } from '@app/components/ui'
import { useFeatureAccess } from '@app/hooks/useFeatureAccess'
import { SURVEY_PATHS } from '../utils/surveyUtils'
import { DefaultSurveyTab } from './partials/DefaultSurveyTab'
import { EventSurveysTab } from './partials/EventSurveysTab'

const PAGE_TITLE = 'Survey Details'

type SurveyTab = 'survey' | 'default'

const TABS: { key: SurveyTab; id: string; label: string; icon: ReactNode }[] = [
  { key: 'survey', id: 'tabSurvey', label: 'Survey', icon: <Icon as={ClipboardList} /> },
  { key: 'default', id: 'tabDefaultSurvey', label: 'Default Survey', icon: <Icon as={FileText} /> },
]

/**
 * Survey Details (`/surveys` for the Admin, menu 212; legacy `survey`): the tabs Survey (the organisation's event surveys with Create, Edit,
 * Delete and View) and Default Survey (the organisation's events answered with the default survey, with View).
 */
export default function SurveyListPage() {
  //#region Hooks
  const navigate = useNavigate()
  const access = useFeatureAccess(SURVEY_PATHS.list)
  //#endregion

  //#region States
  const [tab, setTab] = useState<SurveyTab>('survey')
  //#endregion

  //#region Handlers
  const handleCreate = () => { void navigate(SURVEY_PATHS.editor) }
  //#endregion

  //#region Render
  return (
    <Stack gap={6}>
      <PageHeader
        id="txtPageTitle"
        title={PAGE_TITLE}
        actions={access.canWrite ? <Button id="btnCreateSurvey" startIcon={<Icon as={Plus} />} onClick={handleCreate}>Create Survey</Button> : undefined}
      />
      <PagePanel>
      <ButtonNavbar id="navSurveys" ariaLabel="Choose Survey" items={TABS} value={tab} onChange={setTab} />
      <Show when={tab === 'survey'} fallback={<DefaultSurveyTab pageTitle={PAGE_TITLE} canWrite={access.canWrite} />}>
        <EventSurveysTab canWrite={access.canWrite} pageTitle={PAGE_TITLE} />
      </Show>
      </PagePanel>
    </Stack>
  )
  //#endregion
}
