import React, { useEffect, useState } from 'react';
import {
  ActivityIndicator,
  Alert,
  Pressable,
  ScrollView,
  StyleSheet,
  Text,
  TextInput,
  View,
} from 'react-native';
import { useLocalSearchParams, useRouter } from 'expo-router';
import {
  createApplication,
  getMe,
  getProject,
  Project,
  User,
} from '@/lib/auth';

const COLORS = {
  background: '#F5F7FF',
  white: '#FFFFFF',
  primary: '#648FF0',
  secondary: '#8870E6',
  text: '#20243A',
  muted: '#858BA3',
  border: '#E8EAF4',
  success: '#16865B',
  successBg: '#E7F8F0',
  danger: '#C64D5A',
};

export default function ProjectDetailsScreen() {
  const router = useRouter();
  const params = useLocalSearchParams<{ id?: string | string[] }>();
  const rawId = Array.isArray(params.id) ? params.id[0] : params.id;
  const projectId = Number(rawId);

  const [project, setProject] = useState<Project | null>(null);
  const [user, setUser] = useState<User | null>(null);
  const [coverLetter, setCoverLetter] = useState('');
  const [loading, setLoading] = useState(true);
  const [submitting, setSubmitting] = useState(false);
  const [error, setError] = useState('');
  const [applied, setApplied] = useState(false);

  useEffect(() => {
    let active = true;

    async function load() {
      try {
        setLoading(true);
        setError('');

        if (!Number.isInteger(projectId) || projectId <= 0) {
          throw new Error('Identifiant du projet invalide.');
        }

        const [projectData, userData] = await Promise.all([
          getProject(projectId),
          getMe(),
        ]);

        if (active) {
          setProject(projectData);
          setUser(userData);
        }
      } catch (err) {
        if (active) {
          setError(
            err instanceof Error
              ? err.message
              : 'Impossible de charger ce projet.'
          );
        }
      } finally {
        if (active) setLoading(false);
      }
    }

    load();

    return () => {
      active = false;
    };
  }, [projectId]);

  const handleApply = async () => {
    if (!project) return;

    if (!coverLetter.trim()) {
      Alert.alert(
        'Lettre de motivation',
        'Écris quelques lignes pour présenter ta motivation.'
      );
      return;
    }

    try {
      setSubmitting(true);

      const result = await createApplication(
        project.projectId,
        coverLetter.trim()
      );

      setApplied(true);

      Alert.alert(
        'Candidature envoyée',
        result.message || 'Ta candidature a été envoyée avec succès.',
        [
          {
            text: 'Voir mes candidatures',
            onPress: () => router.push('/applications'),
          },
          { text: 'Rester ici', style: 'cancel' },
        ]
      );
    } catch (err) {
      Alert.alert(
        'Impossible de postuler',
        err instanceof Error
          ? err.message
          : 'Une erreur est survenue. Réessaie.'
      );
    } finally {
      setSubmitting(false);
    }
  };

  if (loading) {
    return (
      <View style={styles.center}>
        <ActivityIndicator size="large" color={COLORS.primary} />
        <Text style={styles.loadingText}>Chargement du projet...</Text>
      </View>
    );
  }

  if (error || !project) {
    return (
      <View style={styles.center}>
        <Text style={styles.errorTitle}>Projet indisponible</Text>
        <Text style={styles.errorText}>
          {error || 'Ce projet est introuvable.'}
        </Text>
        <Pressable style={styles.primaryButton} onPress={() => router.back()}>
          <Text style={styles.primaryButtonText}>Retour</Text>
        </Pressable>
      </View>
    );
  }

  const isOpen = project.status?.toLowerCase() === 'open';
  const isOwner = user?.userId === project.ownerId;
  const canApply = isOpen && !isOwner && user?.role?.toLowerCase() !== 'projectowner';

  return (
    <ScrollView
      style={styles.container}
      contentContainerStyle={styles.content}
      showsVerticalScrollIndicator={false}
    >
      <Pressable style={styles.backButton} onPress={() => router.back()}>
        <Text style={styles.backText}>‹  Retour aux projets</Text>
      </Pressable>

      <View style={styles.hero}>
        <View style={styles.heroTop}>
          <Text style={styles.eyebrow}>SKILLBRIDGE · PROJET</Text>
          <View style={[styles.statusBadge, isOpen ? styles.openBadge : styles.closedBadge]}>
            <Text style={[styles.statusText, isOpen ? styles.openText : styles.closedText]}>
              {project.status || 'Inconnu'}
            </Text>
          </View>
        </View>

        <Text style={styles.title}>{project.title}</Text>
        <Text style={styles.createdAt}>
          Publié le {formatDate(project.createdAt)}
        </Text>

        <View style={styles.ownerCard}>
          <View style={styles.avatar}>
            <Text style={styles.avatarText}>
              {project.owner?.fullName?.charAt(0)?.toUpperCase() || '?'}
            </Text>
          </View>
          <View style={styles.ownerInfo}>
            <Text style={styles.ownerLabel}>Proposé par</Text>
            <Text style={styles.ownerName}>
              {project.owner?.fullName || 'Propriétaire inconnu'}
            </Text>
            {!!project.owner?.specialty && (
              <Text style={styles.ownerExtra}>{project.owner.specialty}</Text>
            )}
            {!!project.owner?.location && (
              <Text style={styles.ownerExtra}>{project.owner.location}</Text>
            )}
          </View>
        </View>
      </View>

      <View style={styles.section}>
        <Text style={styles.sectionTitle}>Description du projet</Text>
        <Text style={styles.bodyText}>
          {project.description || 'Aucune description disponible.'}
        </Text>
      </View>

      {!!project.objectives && (
        <View style={styles.section}>
          <Text style={styles.sectionTitle}>Objectifs</Text>
          <Text style={styles.bodyText}>{project.objectives}</Text>
        </View>
      )}

      {!!project.deliverables && (
        <View style={styles.section}>
          <Text style={styles.sectionTitle}>Livrables attendus</Text>
          <Text style={styles.bodyText}>{project.deliverables}</Text>
        </View>
      )}

      <View style={styles.section}>
        <Text style={styles.sectionTitle}>Compétences recherchées</Text>
        {project.skills?.length ? (
          <View style={styles.skillsContainer}>
            {project.skills.map((skill) => (
              <View key={skill.skillId} style={styles.skillBadge}>
                <Text style={styles.skillText}>{skill.name}</Text>
              </View>
            ))}
          </View>
        ) : (
          <Text style={styles.bodyText}>Aucune compétence précisée.</Text>
        )}
      </View>

      <View style={styles.section}>
        <Text style={styles.sectionTitle}>Planning du projet</Text>
        <InfoRow label="Date de début" value={formatDate(project.startDate)} />
        <InfoRow label="Date de fin" value={formatDate(project.endDate)} />
        <InfoRow label="Date limite" value={formatDate(project.deadline)} />
      </View>

      {canApply && !applied && (
        <View style={styles.applicationSection}>
          <Text style={styles.applicationTitle}>Intéressé(e) par ce projet ?</Text>
          <Text style={styles.applicationSubtitle}>
            Présente ta motivation au propriétaire du projet.
          </Text>

          <Text style={styles.inputLabel}>Lettre de motivation</Text>
          <TextInput
            style={styles.textArea}
            value={coverLetter}
            onChangeText={setCoverLetter}
            placeholder="Explique pourquoi tu souhaites participer à ce projet..."
            placeholderTextColor={COLORS.muted}
            multiline
            textAlignVertical="top"
            maxLength={1000}
          />

          <Text style={styles.counter}>{coverLetter.length}/1000 caractères</Text>

          <Pressable
            style={[styles.primaryButton, submitting && styles.disabledButton]}
            onPress={handleApply}
            disabled={submitting}
          >
            {submitting ? (
              <ActivityIndicator color={COLORS.white} />
            ) : (
              <Text style={styles.primaryButtonText}>Envoyer ma candidature</Text>
            )}
          </Pressable>
        </View>
      )}

      {applied && (
        <View style={styles.successBox}>
          <Text style={styles.successTitle}>Candidature envoyée !</Text>
          <Text style={styles.successText}>
            Tu peux suivre son évolution dans la rubrique Mes candidatures.
          </Text>
          <Pressable onPress={() => router.push('/applications')}>
            <Text style={styles.successLink}>Voir mes candidatures →</Text>
          </Pressable>
        </View>
      )}

      {isOwner && (
        <View style={styles.infoBox}>
          <Text style={styles.infoText}>
            Tu es le propriétaire de ce projet. Tu ne peux pas y postuler.
          </Text>
        </View>
      )}

      {!isOpen && !isOwner && (
        <View style={styles.infoBox}>
          <Text style={styles.infoText}>
            Ce projet n'accepte actuellement plus de candidatures.
          </Text>
        </View>
      )}

      <View style={styles.footer}>
        <Text style={styles.footerText}>SkillBridge · Connecter les talents aux projets</Text>
      </View>
    </ScrollView>
  );
}

function InfoRow({ label, value }: { label: string; value: string }) {
  return (
    <View style={styles.infoRow}>
      <Text style={styles.infoLabel}>{label}</Text>
      <Text style={styles.infoValue}>{value}</Text>
    </View>
  );
}

function formatDate(value?: string | null) {
  if (!value) return 'Non définie';

  const date = new Date(value);
  if (Number.isNaN(date.getTime())) return 'Non définie';

  return date.toLocaleDateString('fr-FR');
}

const styles = StyleSheet.create({
  container: {
    flex: 1,
    backgroundColor: COLORS.background,
  },
  content: {
    padding: 20,
    paddingTop: 25,
    paddingBottom: 45,
  },
  center: {
    flex: 1,
    backgroundColor: COLORS.background,
    alignItems: 'center',
    justifyContent: 'center',
    padding: 25,
  },
  loadingText: {
    color: COLORS.muted,
    marginTop: 13,
    fontSize: 13,
  },
  errorTitle: {
    color: COLORS.text,
    fontSize: 20,
    fontWeight: '800',
    marginBottom: 10,
  },
  errorText: {
    color: COLORS.muted,
    textAlign: 'center',
    marginBottom: 20,
  },
  backButton: {
    marginBottom: 18,
    alignSelf: 'flex-start',
  },
  backText: {
    color: COLORS.primary,
    fontWeight: '800',
    fontSize: 14,
  },
  hero: {
    backgroundColor: COLORS.white,
    borderRadius: 20,
    borderWidth: 1,
    borderColor: COLORS.border,
    padding: 19,
    marginBottom: 15,
  },
  heroTop: {
    flexDirection: 'row',
    justifyContent: 'space-between',
    alignItems: 'center',
    marginBottom: 15,
  },
  eyebrow: {
    color: COLORS.secondary,
    fontSize: 10,
    fontWeight: '900',
    letterSpacing: 1.5,
  },
  statusBadge: {
    borderRadius: 20,
    paddingHorizontal: 10,
    paddingVertical: 6,
  },
  openBadge: {
    backgroundColor: COLORS.successBg,
  },
  closedBadge: {
    backgroundColor: '#F0F0F4',
  },
  statusText: {
    fontSize: 10,
    fontWeight: '800',
  },
  openText: {
    color: COLORS.success,
  },
  closedText: {
    color: COLORS.muted,
  },
  title: {
    color: COLORS.text,
    fontSize: 25,
    fontWeight: '900',
    lineHeight: 32,
  },
  createdAt: {
    color: COLORS.muted,
    fontSize: 12,
    marginTop: 8,
  },
  ownerCard: {
    flexDirection: 'row',
    alignItems: 'center',
    backgroundColor: '#F7F8FF',
    padding: 13,
    borderRadius: 14,
    marginTop: 20,
  },
  avatar: {
    width: 43,
    height: 43,
    borderRadius: 15,
    backgroundColor: '#E7EDFF',
    alignItems: 'center',
    justifyContent: 'center',
    marginRight: 12,
  },
  avatarText: {
    color: COLORS.primary,
    fontSize: 19,
    fontWeight: '900',
  },
  ownerInfo: {
    flex: 1,
  },
  ownerLabel: {
    color: COLORS.muted,
    fontSize: 10,
  },
  ownerName: {
    color: COLORS.text,
    fontSize: 14,
    fontWeight: '800',
    marginTop: 2,
  },
  ownerExtra: {
    color: COLORS.muted,
    fontSize: 11,
    marginTop: 3,
  },
  section: {
    backgroundColor: COLORS.white,
    borderRadius: 17,
    borderWidth: 1,
    borderColor: COLORS.border,
    padding: 17,
    marginBottom: 13,
  },
  sectionTitle: {
    color: COLORS.text,
    fontSize: 15,
    fontWeight: '900',
    marginBottom: 12,
  },
  bodyText: {
    color: '#626982',
    fontSize: 13,
    lineHeight: 22,
  },
  skillsContainer: {
    flexDirection: 'row',
    flexWrap: 'wrap',
    gap: 8,
  },
  skillBadge: {
    backgroundColor: '#F0EEFF',
    paddingHorizontal: 12,
    paddingVertical: 8,
    borderRadius: 9,
  },
  skillText: {
    color: COLORS.secondary,
    fontSize: 12,
    fontWeight: '800',
  },
  infoRow: {
    flexDirection: 'row',
    justifyContent: 'space-between',
    paddingVertical: 10,
    borderBottomWidth: 1,
    borderBottomColor: '#F0F1F7',
  },
  infoLabel: {
    color: COLORS.muted,
    fontSize: 12,
  },
  infoValue: {
    color: COLORS.text,
    fontSize: 12,
    fontWeight: '700',
  },
  applicationSection: {
    backgroundColor: COLORS.white,
    borderRadius: 18,
    borderWidth: 1,
    borderColor: '#DDE4FF',
    padding: 18,
    marginTop: 3,
  },
  applicationTitle: {
    color: COLORS.text,
    fontSize: 18,
    fontWeight: '900',
  },
  applicationSubtitle: {
    color: COLORS.muted,
    fontSize: 12,
    lineHeight: 19,
    marginTop: 6,
    marginBottom: 18,
  },
  inputLabel: {
    color: COLORS.text,
    fontSize: 12,
    fontWeight: '800',
    marginBottom: 8,
  },
  textArea: {
    minHeight: 125,
    borderWidth: 1,
    borderColor: COLORS.border,
    borderRadius: 13,
    padding: 13,
    color: COLORS.text,
    fontSize: 13,
    backgroundColor: '#FBFCFF',
  },
  counter: {
    color: COLORS.muted,
    fontSize: 10,
    textAlign: 'right',
    marginTop: 6,
    marginBottom: 13,
  },
  primaryButton: {
    minHeight: 49,
    borderRadius: 13,
    backgroundColor: COLORS.primary,
    alignItems: 'center',
    justifyContent: 'center',
    paddingHorizontal: 15,
    marginTop: 5,
  },
  primaryButtonText: {
    color: COLORS.white,
    fontSize: 13,
    fontWeight: '900',
  },
  disabledButton: {
    opacity: 0.6,
  },
  successBox: {
    backgroundColor: COLORS.successBg,
    borderRadius: 15,
    padding: 17,
    marginTop: 5,
  },
  successTitle: {
    color: COLORS.success,
    fontSize: 16,
    fontWeight: '900',
  },
  successText: {
    color: '#477965',
    fontSize: 12,
    lineHeight: 19,
    marginTop: 6,
  },
  successLink: {
    color: COLORS.success,
    fontWeight: '900',
    fontSize: 12,
    marginTop: 12,
  },
  infoBox: {
    backgroundColor: '#EEF1FF',
    borderRadius: 14,
    padding: 15,
    marginTop: 5,
  },
  infoText: {
    color: '#58638C',
    fontSize: 12,
    lineHeight: 19,
  },
  footer: {
    alignItems: 'center',
    paddingTop: 25,
  },
  footerText: {
    color: COLORS.muted,
    fontSize: 10,
  },
});
