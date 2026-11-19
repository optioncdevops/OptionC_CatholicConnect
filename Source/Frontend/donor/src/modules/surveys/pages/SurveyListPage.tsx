import { useState } from 'react'
import { PageHeader, Show, Stack } from '@app/components/layout'
import { Tabs } from '@app/components/ui'
import { useFeatureAccess } from '@app/hooks/useFeatureAccess'
import { SURVEY_PATHS } from '../utils/surveyUtils'
import { DefaultSurveyTab } from './partials/DefaultSurveyTab'
import { EventSurveysTab } from './partials/EventSurveysTab'

const PAGE_TITLE = 'Survey Details'

type SurveyTab = 'survey' | 'default'

const TABS: { key: SurveyTab; id: string; label: string }[] = [
  { key: 'survey', id: 'tabSurvey', label: 'Survey' },
  { key: 'default', id: 'tabDefaultSurvey', label: 'Default Survey' },
]

/**
 * Survey Details (`/surveys` for the Admin, menu 212; legacy `survey`): the tabs Survey (the organisation's event surveys with Create, Edit,
 * Delete and View) and Default Survey (the organisation's events answered with the default survey, with View).
 */
export default function SurveyListPage() {
  //#region Hooks
  const access = useFeatureAccess(SURVEY_PATHS.list)
  //#endregion

  //#region States
  const [tab, setTab] = useState<SurveyTab>('survey')
  //#endregion

  //#region Render
  return (
    <Stack gap={6}>
      <PageHeader id="txtPageTitle" title={PAGE_TITLE} />
      <Tabs id="tabsSurveys" items={TABS} value={tab} onChange={setTab} />
      <Show when={tab === 'survey'} fallback={<DefaultSurveyTab pageTitle={PAGE_TITLE} />}>
        <EventSurveysTab canWrite={access.canWrite} pageTitle={PAGE_TITLE} />
      </Show>
    </Stack>
  )
  //#endregion
}
