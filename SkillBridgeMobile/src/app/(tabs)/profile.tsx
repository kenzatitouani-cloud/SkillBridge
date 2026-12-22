
import React, { useCallback, useState } from 'react';
import {
  ActivityIndicator,
  Alert,
  Image,
  ScrollView,
  StyleSheet,
  Text,
  TouchableOpacity,
  View,
} from 'react-native';

import { useFocusEffect, router } from 'expo-router';
import { SafeAreaView } from 'react-native-safe-area-context';
import * as ImagePicker from 'expo-image-picker';
import * as DocumentPicker from 'expo-document-picker';
import * as FileSystem from 'expo-file-system/legacy';
import * as Sharing from 'expo-sharing';

import {
  API_URL,
  getMyCvDownloadUrl,
  getMyProfile,
  Profile,
  uploadMyCv,
  uploadProfilePhoto,
} from '../../lib/auth';

export default function ProfileScreen() {
  const [profile, setProfile] = useState<Profile | null>(null);
  const [loading, setLoading] = useState(true);
  const [uploadingPhoto, setUploadingPhoto] = useState(false);
  const [uploadingCv, setUploadingCv] = useState(false);
  const [downloadingCv, setDownloadingCv] = useState(false);

  const loadProfile = async () => {
    try {
      const data = await getMyProfile();
      setProfile(data);
    } catch (error) {
      Alert.alert(
        'Erreur',
        error instanceof Error
          ? error.message
          : 'Impossible de charger le profil.'
      );
    } finally {
      setLoading(false);
    }
  };

  useFocusEffect(
    useCallback(() => {
      loadProfile();
    }, [])
  );

  const choosePhoto = async () => {
    try {
      const permission =
        await ImagePicker.requestMediaLibraryPermissionsAsync();

      if (!permission.granted) {
        Alert.alert(
          'Permission nécessaire',
          'Autorise SkillBridge à accéder à ta galerie pour choisir une photo.'
        );
        return;
      }

      const result = await ImagePicker.launchImageLibraryAsync({
        mediaTypes: ['images'],
        allowsEditing: true,
        aspect: [1, 1],
        quality: 0.8,
      });

      if (result.canceled || !result.assets?.length) return;

      const asset = result.assets[0];
      const uri = asset.uri;
      const extension = uri.split('.').pop()?.split('?')[0]?.toLowerCase();

      let type = 'image/jpeg';
      let name = 'profile.jpg';

      if (extension === 'png') {
        type = 'image/png';
        name = 'profile.png';
      } else if (extension === 'webp') {
        type = 'image/webp';
        name = 'profile.webp';
      } else if (extension === 'jpg' || extension === 'jpeg') {
        type = 'image/jpeg';
        name = 'profile.jpg';
      }

      setUploadingPhoto(true);

      await uploadProfilePhoto(uri, name, type);
      await loadProfile();

      Alert.alert('Succès', 'Ta photo de profil a été mise à jour.');
    } catch (error) {
      Alert.alert(
        'Erreur',
        error instanceof Error
          ? error.message
          : 'Impossible d’envoyer la photo.'
      );
    } finally {
      setUploadingPhoto(false);
    }
  };

  const chooseCv = async () => {
    try {
      const result = await DocumentPicker.getDocumentAsync({
        type: 'application/pdf',
        copyToCacheDirectory: true,
        multiple: false,
      });

      if (result.canceled || !result.assets?.length) return;

      const file = result.assets[0];

      if (file.size && file.size > 10 * 1024 * 1024) {
        Alert.alert(
          'Fichier trop volumineux',
          'Le CV ne doit pas dépasser 10 Mo.'
        );
        return;
      }

      if (!file.name.toLowerCase().endsWith('.pdf')) {
        Alert.alert('Format invalide', 'Sélectionne un fichier PDF.');
        return;
      }

      setUploadingCv(true);

      await uploadMyCv(
        file.uri,
        file.name,
        file.mimeType || 'application/pdf'
      );

      await loadProfile();

      Alert.alert('Succès', 'Ton CV a été envoyé avec succès.');
    } catch (error) {
      Alert.alert(
        'Erreur',
        error instanceof Error
          ? error.message
          : 'Impossible d’envoyer le CV.'
      );
    } finally {
      setUploadingCv(false);
    }
  };

  const downloadCv = async () => {
    try {
      setDownloadingCv(true);

      const download = await getMyCvDownloadUrl();

      if (!FileSystem.documentDirectory) {
        throw new Error('Le dossier de téléchargement est indisponible.');
      }

      const destination =
        `${FileSystem.documentDirectory}SkillBridge_CV.pdf`;

      const result = await FileSystem.downloadAsync(
        download.url,
        destination,
        {
          headers: download.headers,
        }
      );

      if (result.status < 200 || result.status >= 300) {
        throw new Error(`Téléchargement impossible (HTTP ${result.status}).`);
      }

      const available = await Sharing.isAvailableAsync();

      if (available) {
        await Sharing.shareAsync(result.uri, {
          mimeType: 'application/pdf',
          dialogTitle: 'Mon CV SkillBridge',
          UTI: 'com.adobe.pdf',
        });
      } else {
        Alert.alert(
          'CV téléchargé',
          'Le fichier a été enregistré dans le stockage de l’application.'
        );
      }
    } catch (error) {
      Alert.alert(
        'Erreur',
        error instanceof Error
          ? error.message
          : 'Impossible de télécharger le CV.'
      );
    } finally {
      setDownloadingCv(false);
    }
  };

  if (loading) {
    return (
      <SafeAreaView style={styles.loading}>
        <ActivityIndicator size="large" color="#6D7FE8" />
        <Text style={styles.muted}>Chargement du profil...</Text>
      </SafeAreaView>
    );
  }

  if (!profile) {
    return (
      <SafeAreaView style={styles.loading}>
        <Text style={styles.muted}>Profil indisponible.</Text>
        <TouchableOpacity
          style={styles.button}
          onPress={() => router.replace('/dashboard')}
        >
          <Text style={styles.buttonText}>Retour</Text>
        </TouchableOpacity>
      </SafeAreaView>
    );
  }

  const initials = profile.fullName
    .split(' ')
    .filter(Boolean)
    .slice(0, 2)
    .map(part => part[0])
    .join('')
    .toUpperCase();

  const photoUrl = profile.profilePictureUrl
    ? profile.profilePictureUrl.startsWith('http')
      ? profile.profilePictureUrl
      : `${API_URL}${profile.profilePictureUrl}`
    : null;

  const Info = ({
    label,
    value,
  }: {
    label: string;
    value?: string | number | null;
  }) => (
    <View style={styles.info}>
      <Text style={styles.infoLabel}>{label}</Text>
      <Text style={styles.infoValue}>
        {value === null || value === undefined || value === ''
          ? 'Non renseigné'
          : String(value)}
      </Text>
    </View>
  );

  return (
    <SafeAreaView style={styles.safe}>
      <ScrollView
        contentContainerStyle={styles.container}
        showsVerticalScrollIndicator={false}
      >
        <View style={styles.top}>
          <TouchableOpacity
            onPress={() => router.replace('/dashboard')}
            style={styles.back}
          >
            <Text style={styles.backText}>‹  Accueil</Text>
          </TouchableOpacity>

          <Text style={styles.topTitle}>Mon profil</Text>
          <View style={{ width: 65 }} />
        </View>

        <View style={styles.hero}>
          <View style={styles.avatar}>
            {photoUrl ? (
              <Image
                source={{ uri: photoUrl }}
                style={styles.avatarImage}
                resizeMode="cover"
              />
            ) : (
              <Text style={styles.avatarText}>{initials || 'SB'}</Text>
            )}
          </View>

          <TouchableOpacity
            style={styles.photoButton}
            onPress={choosePhoto}
            disabled={uploadingPhoto}
          >
            {uploadingPhoto ? (
              <ActivityIndicator color="#FFFFFF" size="small" />
            ) : (
              <Text style={styles.photoButtonText}>
                📷  Modifier la photo
              </Text>
            )}
          </TouchableOpacity>

          <Text style={styles.name}>{profile.fullName}</Text>
          <Text style={styles.email}>{profile.email}</Text>

          <View style={styles.roleBadge}>
            <Text style={styles.roleText}>{profile.role}</Text>
          </View>

          <TouchableOpacity
            style={styles.editButton}
            onPress={() => router.push('/edit-profile')}
          >
            <Text style={styles.editButtonText}>
              ✎  Modifier mon profil
            </Text>
          </TouchableOpacity>
        </View>

        <View style={styles.card}>
          <Text style={styles.sectionTitle}>À PROPOS</Text>
          <Text style={styles.bio}>
            {profile.bio || 'Aucune description pour le moment.'}
          </Text>
        </View>

        <View style={styles.card}>
          <Text style={styles.sectionTitle}>
            INFORMATIONS PERSONNELLES
          </Text>
          <Info label="Nom complet" value={profile.fullName} />
          <Info label="Adresse email" value={profile.email} />
          <Info label="Localisation" value={profile.location} />
          <Info label="Formation" value={profile.education} />
        </View>

        <View style={styles.card}>
          <Text style={styles.sectionTitle}>
            INFORMATIONS PROFESSIONNELLES
          </Text>
          <Info label="Spécialité" value={profile.specialty} />
          <Info label="Expérience" value={profile.experience} />
          <Info label="Disponibilité" value={profile.availability} />
          <Info label="Type de rémunération" value={profile.rateType} />
          <Info label="Tarif souhaité" value={profile.desiredRate} />
          <Info label="Portfolio" value={profile.portfolioUrl} />
        </View>

        <View style={styles.card}>
          <Text style={styles.sectionTitle}>MON CV</Text>

          <View style={styles.cvStatus}>
            <Text style={styles.cvIcon}>📄</Text>
            <View style={styles.cvTextContainer}>
              <Text style={styles.cvTitle}>
                {profile.hasCv ? 'CV enregistré' : 'Aucun CV ajouté'}
              </Text>
              <Text style={styles.cvSubtitle}>
                {profile.hasCv
                  ? 'Ton CV est disponible sur ton compte.'
                  : 'Ajoute ton CV au format PDF (10 Mo maximum).'}
              </Text>
            </View>
          </View>

          <TouchableOpacity
            style={styles.cvUploadButton}
            onPress={chooseCv}
            disabled={uploadingCv}
          >
            {uploadingCv ? (
              <ActivityIndicator color="#FFFFFF" />
            ) : (
              <Text style={styles.cvUploadText}>
                {profile.hasCv ? 'Remplacer mon CV' : 'Importer mon CV PDF'}
              </Text>
            )}
          </TouchableOpacity>

          {profile.hasCv && (
            <TouchableOpacity
              style={styles.cvDownloadButton}
              onPress={downloadCv}
              disabled={downloadingCv}
            >
              {downloadingCv ? (
                <ActivityIndicator color="#687DE5" />
              ) : (
                <Text style={styles.cvDownloadText}>
                  ↓  Télécharger / partager mon CV
                </Text>
              )}
            </TouchableOpacity>
          )}
        </View>

        <View style={styles.card}>
          <Text style={styles.sectionTitle}>MES COMPÉTENCES</Text>

          {profile.skills.length === 0 ? (
            <Text style={styles.bio}>
              Aucune compétence associée à ton profil.
            </Text>
          ) : (
            <View style={styles.skills}>
              {profile.skills.map(skill => (
                <View key={skill.skillId} style={styles.skill}>
                  <Text style={styles.skillName}>{skill.name}</Text>
                  {!!skill.level && (
                    <Text style={styles.skillLevel}>{skill.level}</Text>
                  )}
                </View>
              ))}
            </View>
          )}
        </View>

        <TouchableOpacity
          style={styles.bottomButton}
          onPress={() => router.replace('/dashboard')}
        >
          <Text style={styles.bottomButtonText}>
            Retour au tableau de bord
          </Text>
        </TouchableOpacity>
      </ScrollView>
    </SafeAreaView>
  );
}

const styles = StyleSheet.create({
  safe: {
    flex: 1,
    backgroundColor: '#F7F8FE',
  },
  loading: {
    flex: 1,
    backgroundColor: '#F7F8FE',
    justifyContent: 'center',
    alignItems: 'center',
  },
  muted: {
    color: '#858CA0',
    marginTop: 12,
  },
  container: {
    padding: 20,
    paddingBottom: 35,
  },
  top: {
    flexDirection: 'row',
    alignItems: 'center',
    justifyContent: 'space-between',
    marginBottom: 22,
  },
  back: {
    width: 65,
  },
  backText: {
    color: '#687DE5',
    fontWeight: '700',
    fontSize: 14,
  },
  topTitle: {
    color: '#202944',
    fontSize: 19,
    fontWeight: '900',
  },
  hero: {
    backgroundColor: '#FFFFFF',
    borderRadius: 24,
    padding: 25,
    alignItems: 'center',
    borderWidth: 1,
    borderColor: '#ECEEFF',
    marginBottom: 17,
  },
  avatar: {
    width: 100,
    height: 100,
    borderRadius: 32,
    backgroundColor: '#E9E9FF',
    alignItems: 'center',
    justifyContent: 'center',
    marginBottom: 10,
    overflow: 'hidden',
  },
  avatarImage: {
    width: '100%',
    height: '100%',
  },
  avatarText: {
    color: '#7169DC',
    fontSize: 29,
    fontWeight: '900',
  },
  photoButton: {
    backgroundColor: '#8870E6',
    borderRadius: 12,
    paddingVertical: 9,
    paddingHorizontal: 15,
    minWidth: 155,
    alignItems: 'center',
    marginBottom: 15,
  },
  photoButtonText: {
    color: '#FFFFFF',
    fontWeight: '800',
    fontSize: 12,
  },
  name: {
    color: '#202944',
    fontSize: 23,
    fontWeight: '900',
    textAlign: 'center',
  },
  email: {
    color: '#858CA0',
    fontSize: 13,
    marginTop: 6,
  },
  roleBadge: {
    backgroundColor: '#F0EEFF',
    borderRadius: 20,
    paddingHorizontal: 15,
    paddingVertical: 7,
    marginTop: 12,
  },
  roleText: {
    color: '#7969DF',
    fontSize: 12,
    fontWeight: '800',
  },
  editButton: {
    backgroundColor: '#6D7FE8',
    borderRadius: 13,
    paddingVertical: 13,
    paddingHorizontal: 22,
    marginTop: 20,
  },
  editButtonText: {
    color: '#FFFFFF',
    fontWeight: '800',
    fontSize: 14,
  },
  card: {
    backgroundColor: '#FFFFFF',
    borderRadius: 19,
    padding: 19,
    borderWidth: 1,
    borderColor: '#ECEEFF',
    marginBottom: 15,
  },
  sectionTitle: {
    color: '#8870E6',
    fontSize: 11,
    fontWeight: '900',
    letterSpacing: 1.2,
    marginBottom: 16,
  },
  bio: {
    color: '#59627A',
    fontSize: 14,
    lineHeight: 22,
  },
  info: {
    paddingVertical: 10,
    borderBottomWidth: 1,
    borderBottomColor: '#F0F1F8',
  },
  infoLabel: {
    color: '#9299AB',
    fontSize: 11,
    marginBottom: 5,
  },
  infoValue: {
    color: '#303A56',
    fontSize: 14,
    fontWeight: '700',
  },
  cvStatus: {
    flexDirection: 'row',
    alignItems: 'center',
    backgroundColor: '#F7F7FF',
    borderRadius: 14,
    padding: 13,
    marginBottom: 14,
  },
  cvIcon: {
    fontSize: 27,
    marginRight: 12,
  },
  cvTextContainer: {
    flex: 1,
  },
  cvTitle: {
    color: '#303A56',
    fontSize: 14,
    fontWeight: '800',
  },
  cvSubtitle: {
    color: '#858CA0',
    fontSize: 12,
    marginTop: 4,
    lineHeight: 18,
  },
  cvUploadButton: {
    backgroundColor: '#6D7FE8',
    borderRadius: 12,
    padding: 14,
    alignItems: 'center',
  },
  cvUploadText: {
    color: '#FFFFFF',
    fontWeight: '800',
    fontSize: 13,
  },
  cvDownloadButton: {
    backgroundColor: '#F0EEFF',
    borderRadius: 12,
    padding: 14,
    alignItems: 'center',
    marginTop: 10,
  },
  cvDownloadText: {
    color: '#687DE5',
    fontWeight: '800',
    fontSize: 13,
  },
  skills: {
    flexDirection: 'row',
    flexWrap: 'wrap',
    gap: 9,
  },
  skill: {
    backgroundColor: '#F1F0FF',
    borderRadius: 12,
    paddingVertical: 9,
    paddingHorizontal: 12,
  },
  skillName: {
    color: '#655BD0',
    fontWeight: '800',
    fontSize: 13,
  },
  skillLevel: {
    color: '#858CA0',
    fontSize: 11,
    marginTop: 3,
  },
  bottomButton: {
    backgroundColor: '#FFFFFF',
    borderWidth: 1,
    borderColor: '#DDE2FA',
    borderRadius: 14,
    padding: 15,
    alignItems: 'center',
    marginTop: 2,
  },
  bottomButtonText: {
    color: '#687DE5',
    fontWeight: '800',
  },
  button: {
    backgroundColor: '#6D7FE8',
    padding: 13,
    borderRadius: 12,
    marginTop: 15,
  },
  buttonText: {
    color: '#FFFFFF',
    fontWeight: '800',
  },
});
