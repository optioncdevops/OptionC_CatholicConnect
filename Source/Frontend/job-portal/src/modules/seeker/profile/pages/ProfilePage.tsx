import { useState } from 'react'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { PageHeader, PagePanel, Stack } from '@app/components/layout'
import { Alert, PageSpinner } from '@app/components/ui'
import { CardCell, CardGrid } from '@app/components/workspace'
import { useMyProfile, useProfileOptions } from '../hooks/useProfile'
import type { ProfileSectionKey } from '../types/Profile.types'
import { ProfileBadgesSection } from './partials/ProfileBadgesSection'
import { ProfileCertificationSection } from './partials/ProfileCertificationSection'
import { ProfileCompletenessCard } from './partials/ProfileCompletenessCard'
import { ProfileEducationSection } from './partials/ProfileEducationSection'
import { ProfileExperienceSection } from './partials/ProfileExperienceSection'
import { ProfileLanguagesSection } from './partials/ProfileLanguagesSection'
import { ProfileSkillsSection } from './partials/ProfileSkillsSection'
import { ProfileSummarySection } from './partials/ProfileSummarySection'

const PAGE_TITLE = 'My Profile'

/**
 * My Profile (`/profile`, Job Seekers only): the completeness bar with what is missing, then one card per section (Summary, Experience, Education,
 * Certifications, Skills, Languages, Verified Badges), each read only with an Edit button that opens its own form; one section is edited at a time and each
 * save replaces that section and reads the profile again. The router's seeker guard sends a poster to the dashboard (the API refuses them with a 403 anyway).
 */
export default function ProfilePage() {
  //#region Hooks
  const profile = useMyProfile()
  const options = useProfileOptions()
  //#endregion

  //#region States
  const [editing, setEditing] = useState<ProfileSectionKey | null>(null)
  //#endregion

  //#region Functions
  const section = (key: ProfileSectionKey) => ({
    pageTitle: PAGE_TITLE,
    editing: editing === key,
    locked: editing !== null && editing !== key,
    onEdit: () => { setEditing(key) },
    onClose: () => { setEditing(null) },
  })
  //#endregion

  //#region Render
  if (profile.isLoading || options.isLoading) return <PageSpinner />
  const loadError = profile.error ?? options.error
  if (loadError || !profile.data || !options.data) return <Alert tone="danger" title={PAGE_TITLE}>{errorMessage(loadError)}</Alert>

  const data = profile.data
  return (
    <Stack gap={6}>
      <PageHeader id="txtPageTitle" title={PAGE_TITLE} />
      <PagePanel>
        <ProfileCompletenessCard profile={data} />
        <ProfileSummarySection profile={data} {...section('summary')} />
        <ProfileExperienceSection profile={data} {...section('experience')} />
        <ProfileEducationSection profile={data} levels={options.data.educationLevels} {...section('education')} />
        <ProfileCertificationSection profile={data} {...section('certifications')} />
        <CardGrid>
          <CardCell span="6" stretch>
            <ProfileSkillsSection profile={data} listed={options.data.skills} {...section('skills')} />
          </CardCell>
          <CardCell span="6" stretch>
            <ProfileLanguagesSection profile={data} levels={options.data.languageLevels} {...section('languages')} />
          </CardCell>
        </CardGrid>
        <ProfileBadgesSection profile={data} {...section('badges')} />
      </PagePanel>
    </Stack>
  )
  //#endregion
}
