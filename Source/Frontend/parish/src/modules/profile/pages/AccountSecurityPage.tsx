import { useState } from 'react'
import { useNavigate } from 'react-router-dom'
import { ArrowLeft, Bell, Eye, Globe, Hammer, History, KeyRound, Lock, ShieldCheck, SlidersHorizontal } from '@app/components/icons/fontAwesome'
import { PageHeader, Show, Stack } from '@app/components/layout'
import { Button, EmptyState, Icon, PrimaryCard, Tabs } from '@app/components/ui'
import type { AccountSection } from '../types/Profile.types'
import { ACCOUNT_SECTIONS, PROFILE_PATH } from '../utils/profileUtils'
import { ChangePasswordCard } from './partials/ChangePasswordCard'
import { PrivacySettingsCard } from './partials/PrivacySettingsCard'

const PAGE_TITLE = 'Account & Security'

/** The icon of each section tab, in the order of the design. */
const SECTION_ICONS: Record<AccountSection, typeof Lock> = {
  preferences: SlidersHorizontal,
  password: KeyRound,
  mfa: ShieldCheck,
  privacy: Eye,
  communication: Bell,
  language: Globe,
  history: History,
  devices: Lock,
}

/**
 * Account & Security (`/account-security`, opened from My Profile): the signed-in user's own settings in the sections of the design. Built: Change
 * Password (the card that was on My Profile) and Privacy Settings (the household's Community Directory listing). User Preferences, Multi-Factor
 * Authentication, Communication Preferences, Language Settings, Login History and Device Management have no API yet and show Coming Soon.
 */
export default function AccountSecurityPage() {
  //#region Hooks
  const navigate = useNavigate()
  //#endregion

  //#region States
  const [section, setSection] = useState<AccountSection>('privacy')
  //#endregion

  //#region Render
  const current = ACCOUNT_SECTIONS.find((item) => item.key === section)
  const tabItems = ACCOUNT_SECTIONS.map((item) => ({ key: item.key, id: item.id, label: item.label, icon: <Icon as={SECTION_ICONS[item.key]} /> }))

  return (
    <Stack gap={6}>
      <PageHeader
        id="txtPageTitle"
        title={PAGE_TITLE}
        breadcrumbs={[{ label: 'My Profile', to: PROFILE_PATH }, { label: PAGE_TITLE }]}
        actions={<Button id="btnBackToProfile" variant="outline" startIcon={<Icon as={ArrowLeft} />} onClick={() => { void navigate(PROFILE_PATH) }}>My Profile</Button>}
      />
      <Tabs id="tabsAccountSecurity" variant="underline" wrap items={tabItems} value={section} onChange={setSection} />
      <Show when={section === 'password'}><ChangePasswordCard pageTitle={PAGE_TITLE} /></Show>
      <Show when={section === 'privacy'}><PrivacySettingsCard pageTitle={PAGE_TITLE} /></Show>
      <Show when={current?.built === false}>
        <PrimaryCard id="cardAccountComingSoon" title={current?.label}>
          <EmptyState icon={<Icon as={Hammer} size="lg" />} title="Coming Soon" description="This section is not built yet." />
        </PrimaryCard>
      </Show>
    </Stack>
  )
  //#endregion
}
