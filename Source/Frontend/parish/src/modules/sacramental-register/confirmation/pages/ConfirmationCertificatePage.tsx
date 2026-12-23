import { ArrowLeft } from '@app/components/icons/fontAwesome'
import { Navigate, useLocation, useNavigate } from 'react-router-dom'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { Alert, Button, Icon, PageSpinner, PrintableDocument } from '@app/components/ui'
import { formatDate } from '@app/utilities/dateFormat'
import { toImageDataUrl } from '@app/utilities/imageData'
import { useConfirmationCertificate } from '../hooks/useConfirmations'
import { confirmationFullName, confirmationIdFromState, confirmationIssuedText, confirmationLetterhead, confirmationRegisterReference } from '../utils/confirmationUtils'

const PAGE_TITLE = 'Confirmation Certificate'

/**
 * The confirmation certificate (`/confirmation-certificate`, the id in `location.state`; legacy "View Certificate", an RDLC PDF): the parish letterhead with its
 * logo, the entry, the member's baptism (the baptism entry, else the date on the member profile; the legacy contract) and the signature line of the parish
 * priest, printed by the browser (decision P29). Nothing is stored; the API reads the entry with the scope of the register, so a parishioner prints the own
 * family's certificates only.
 */
export default function ConfirmationCertificatePage() {
  //#region Hooks
  const navigate = useNavigate()
  const location = useLocation()
  const id = confirmationIdFromState(location.state)
  const certificate = useConfirmationCertificate(id)
  //#endregion

  //#region Render
  if (id === undefined) return <Navigate to="/confirmation" replace />
  if (certificate.isLoading) return <PageSpinner />
  if (certificate.error || !certificate.data) return <Alert tone="danger" title={PAGE_TITLE}>{errorMessage(certificate.error)}</Alert>

  const { entry, parish, issuedOn } = certificate.data

  return (
    <PrintableDocument
      id="docConfirmationCertificate"
      printButtonId="btnPrintCertificate"
      actions={<Button id="btnBackToConfirmations" variant="outline" startIcon={<Icon as={ArrowLeft} />} onClick={() => { void navigate('/confirmation') }}>Back</Button>}
      title="Certificate Of Confirmation"
      letterhead={confirmationLetterhead(certificate.data)}
      logoSrc={toImageDataUrl(parish.logo, parish.logoContentType)}
      logoAlt={parish.parishName}
      intro="This is to certify that, according to the confirmation register of this parish, the person named below received the Sacrament of Confirmation."
      fields={[
        { id: 'txtCertificateName', label: 'Name', value: confirmationFullName(entry) },
        { id: 'txtCertificateConfirmationName', label: 'Confirmation Name', value: entry.confirmationName },
        { id: 'txtCertificateFather', label: 'Father Name', value: entry.fatherName },
        { id: 'txtCertificateMother', label: 'Mother Name', value: entry.motherName },
        { id: 'txtCertificateConfirmationDate', label: 'Date Of Confirmation', value: formatDate(entry.confirmationDate) },
        { id: 'txtCertificatePlace', label: 'Place Of Confirmation', value: entry.place },
        { id: 'txtCertificateMinister', label: 'Minister', value: entry.ministerName },
        { id: 'txtCertificateSponsor', label: 'Sponsor', value: entry.sponsorName },
        { id: 'txtCertificateBaptismName', label: 'Baptism Name', value: entry.baptismName },
        { id: 'txtCertificateBaptismDate', label: 'Date Of Baptism', value: entry.baptismDate ? formatDate(entry.baptismDate) : undefined },
        { id: 'txtCertificateBaptismParish', label: 'Parish Of Baptism', value: entry.baptismParishName },
        { id: 'txtCertificateBaptismPlace', label: 'Place Of Baptism', value: entry.baptismPlace },
        { id: 'txtCertificateCode', label: 'Confirmation Code', value: entry.code },
        { id: 'txtCertificateRegister', label: 'Register', value: confirmationRegisterReference(entry) },
      ]}
      notes={entry.notations}
      notesLabel="Notations"
      issued={confirmationIssuedText(issuedOn)}
      signatures={[{ id: 'txtSignaturePastor', label: 'Parish Priest', name: parish.pastorName ?? undefined, imageSrc: toImageDataUrl(parish.pastorSignature, parish.pastorSignatureContentType), imageAlt: 'Parish Priest Signature' }, { id: 'txtSignatureSeal', label: 'Parish Seal' }]}
    />
  )
  //#endregion
}
