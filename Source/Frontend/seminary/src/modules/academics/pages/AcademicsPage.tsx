import { useState } from 'react'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { PageHeader, Show, Stack } from '@app/components/layout'
import { Alert, PageSpinner, TabPanel, Tabs } from '@app/components/ui'
import { useAcademicsLookups, useSemesters } from '../hooks/useAcademics'
import type { AcademicsTab } from '../types/Academics.types'
import { CoursesTab } from './partials/CoursesTab'
import { TranscriptsTab } from './partials/TranscriptsTab'

const PAGE_TITLE = 'Academics'

/**
 * Academics: Courses And Grades by semester (Fall, January Term, Spring, Summer) and, for an Admin, the Transcripts. Only the grade of the seminary's grade
 * scale is recorded; there is no GPA. A locked semester's passing grades are the completed courses on the seminarian's transcript.
 */
export default function AcademicsPage() {
  //#region Hooks
  const { data: semesters = [], isLoading, error } = useSemesters()
  const { data: lookups } = useAcademicsLookups()
  //#endregion

  //#region States
  const [tab, setTab] = useState<AcademicsTab>('courses')
  //#endregion

  //#region Render
  const showTranscripts = lookups?.canRelease ?? false
  return (
    <Stack gap={5}>
      <PageHeader id="txtPageTitle" title={PAGE_TITLE} />
      <Show when={showTranscripts}>
        <Tabs id="tabsAcademics" value={tab} onChange={setTab} items={[{ key: 'courses', id: 'tabCoursesAndGrades', label: 'Courses And Grades' }, { key: 'transcripts', id: 'tabTranscripts', label: 'Transcripts' }]} />
      </Show>
      <Show when={error}>
        <Alert tone="danger" title={PAGE_TITLE}>{errorMessage(error)}</Alert>
      </Show>
      <Show when={isLoading}>
        <PageSpinner />
      </Show>
      <Show when={!isLoading && (tab === 'courses' || !showTranscripts)}>
        <TabPanel tabsId="tabsAcademics" tabKey="courses" tabId="tabCoursesAndGrades">
          <CoursesTab semesters={semesters} lookups={lookups} />
        </TabPanel>
      </Show>
      <Show when={showTranscripts && tab === 'transcripts'}>
        <TabPanel tabsId="tabsAcademics" tabKey="transcripts" tabId="tabTranscripts">
          <TranscriptsTab />
        </TabPanel>
      </Show>
    </Stack>
  )
  //#endregion
}
