import { useState } from 'react'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { PageHeader, PagePanel, Show, Stack } from '@app/components/layout'
import { FileText, GraduationCap } from '@app/components/icons/fontAwesome'
import { Alert, ButtonNavbar, Icon, PageSpinner } from '@app/components/ui'
import { useAcademicsLookups } from '../hooks/useAcademics'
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
  const { data: lookups, isLoading, error } = useAcademicsLookups()
  //#endregion

  //#region States
  const [tab, setTab] = useState<AcademicsTab>('courses')
  //#endregion

  //#region Render
  const showTranscripts = lookups?.caller.isAdmin ?? false
  const showCourses = !isLoading && (tab === 'courses' || !showTranscripts)
  return (
    <Stack gap={5}>
      {/* The Courses tab draws the page header itself, with its semester actions in the title band. */}
      <Show when={!showCourses}>
        <PageHeader id="txtPageTitle" title={PAGE_TITLE} />
      </Show>
      <Show when={showTranscripts}>
        <PagePanel>
          <ButtonNavbar
            id="navAcademics"
            ariaLabel="Choose Section"
            value={tab}
            onChange={setTab}
            items={[
              { key: 'courses', id: 'tabCoursesAndGrades', label: 'Courses And Grades', icon: <Icon as={GraduationCap} /> },
              { key: 'transcripts', id: 'tabTranscripts', label: 'Transcripts', icon: <Icon as={FileText} /> },
            ]}
          />
        </PagePanel>
      </Show>
      <Show when={error}>
        <Alert tone="danger" title={PAGE_TITLE}>{errorMessage(error)}</Alert>
      </Show>
      <Show when={isLoading}>
        <PageSpinner />
      </Show>
      <Show when={showCourses}>
        <CoursesTab lookups={lookups} pageTitle={PAGE_TITLE} />
      </Show>
      <Show when={showTranscripts && tab === 'transcripts'}>
        <TranscriptsTab />
      </Show>
    </Stack>
  )
  //#endregion
}
