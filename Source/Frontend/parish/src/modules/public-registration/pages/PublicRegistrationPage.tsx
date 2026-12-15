import { useNavigate } from 'react-router-dom'
import { Grid, Heading, PublicSiteSection, Stack, Text } from '@app/components/layout'
import { House, UserRound } from '@app/components/icons/fontAwesome'
import { ChoiceCard, PrimaryCard } from '@app/components/ui'
import { RegistrationFrame } from '../components/RegistrationFrame'
import { REGISTRATION_PATHS, registrationUrl } from '../utils/publicRegistrationUtils'

const PAGE_TITLE = 'Registration'

/** The three steps of the How It Works section. */
const STEPS = [
  { title: '1. Choose A Registration', description: 'Register your whole family together, or register yourself as a member.' },
  { title: '2. Fill In The Form', description: 'Enter your details and address. It takes only a few minutes and needs no account.' },
  { title: '3. The Parish Reviews It', description: 'The parish office reviews your registration and gets in touch with you.' },
] as const

/**
 * The start of a parish's public online registration (`/register?key=`, legacy `registeration-form?parish=`; no sign-in), laid out like a website on the
 * module's `RegistrationFrame` (shared `PublicSiteShell`): the parish name as the headline, the choice of Register As Family or Register As Member (each opens
 * its own form page with the same key) and How It Works. The key is the parish's random registration key (P36); a closed parish shows no choice.
 */
export default function PublicRegistrationPage() {
  //#region Hooks
  const navigate = useNavigate()
  //#endregion

  //#region Render
  return (
    <RegistrationFrame title={PAGE_TITLE} intro="Welcome! Become part of our parish community. Register your family or yourself online, and the parish office will be in touch.">
      {(registrationKey) => (
        <>
          <PublicSiteSection id="secChooseRegistration" heading="How Would You Like To Register?" description="Choose the registration that fits you. You can come back here to register someone else afterwards.">
            <Grid cols={2} gap={6}>
              <ChoiceCard
                id="btnRegisterAsFamily"
                icon={House}
                title="Register As Family"
                description="Register your household in one go: the family details, your home address and every member of the family."
                points={['Family name, phone and e-mail', 'Home and mailing address', 'Every member, with the head of the family']}
                actionLabel="Start Family Registration"
                featured
                onClick={() => { void navigate(registrationUrl(REGISTRATION_PATHS.family, registrationKey)) }}
              />
              <ChoiceCard
                id="btnRegisterAsMember"
                icon={UserRound}
                title="Register As Member"
                description="Register yourself on your own. The parish links you to a family when it approves your registration."
                points={['Your personal details and e-mail', 'Your own address', 'Studies, occupation and income (optional)']}
                actionLabel="Start Member Registration"
                onClick={() => { void navigate(registrationUrl(REGISTRATION_PATHS.member, registrationKey)) }}
              />
            </Grid>
          </PublicSiteSection>
          <PublicSiteSection id="secHowItWorks" heading="How It Works">
            <Grid cols={3} gap={6}>
              {STEPS.map((step) => (
                <PrimaryCard key={step.title}>
                  <Stack gap={2}>
                    <Heading level={3}>{step.title}</Heading>
                    <Text tone="muted">{step.description}</Text>
                  </Stack>
                </PrimaryCard>
              ))}
            </Grid>
          </PublicSiteSection>
        </>
      )}
    </RegistrationFrame>
  )
  //#endregion
}
