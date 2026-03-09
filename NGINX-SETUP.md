# 🚀 Guia de Configuração do Nginx no VPS

## 1️⃣ Instalar Nginx (se ainda não tiver)
```bash
sudo apt update
sudo apt install nginx -y
sudo systemctl enable nginx
sudo systemctl start nginx
```

## 2️⃣ Criar arquivo de configuração
```bash
sudo nano /etc/nginx/sites-available/ecobuilder-api
```

Cole o conteúdo do arquivo `nginx-config.conf` (está na raiz do projeto)

**⚠️ IMPORTANTE:** Troque `api.ecobuilder.com` pelo seu domínio real ou IP

## 3️⃣ Ativar o site
```bash
# Criar link simbólico
sudo ln -s /etc/nginx/sites-available/ecobuilder-api /etc/nginx/sites-enabled/

# Remover configuração padrão (opcional)
sudo rm /etc/nginx/sites-enabled/default
```

## 4️⃣ Testar e reiniciar Nginx
```bash
# Testar configuração
sudo nginx -t

# Se estiver OK, reiniciar
sudo systemctl restart nginx
```

## 5️⃣ Configurar Firewall (se estiver usando UFW)
```bash
sudo ufw allow 'Nginx Full'
sudo ufw allow 80/tcp
sudo ufw allow 443/tcp
sudo ufw status
```

## 6️⃣ Verificar se está funcionando
```bash
# Ver logs em tempo real
sudo tail -f /var/log/nginx/ecobuilder-api-access.log
sudo tail -f /var/log/nginx/ecobuilder-api-error.log

# Testar a API
curl http://localhost/listen
curl http://SEU_IP/listen
```

## 7️⃣ (OPCIONAL) Configurar HTTPS com Let's Encrypt
```bash
# Instalar certbot
sudo apt install certbot python3-certbot-nginx -y

# Obter certificado SSL
sudo certbot --nginx -d api.ecobuilder.com

# Certbot vai configurar automaticamente o HTTPS
# O certificado renova automaticamente
```

## 🔍 Comandos úteis
```bash
# Ver status do Nginx
sudo systemctl status nginx

# Reiniciar Nginx
sudo systemctl restart nginx

# Recarregar configuração (sem downtime)
sudo systemctl reload nginx

# Ver logs de erro
sudo tail -f /var/log/nginx/error.log

# Testar configuração
sudo nginx -t
```

## 📌 Estrutura final
```
API Docker: localhost:5000
Nginx: porta 80 (HTTP) e 443 (HTTPS)
Nginx faz proxy reverso para localhost:5000
```

## ⚠️ Troubleshooting
Se der erro de conexão:
1. Verifique se o container está rodando: `docker ps`
2. Verifique se a porta 5000 está ouvindo: `netstat -tlnp | grep 5000`
3. Verifique os logs do Nginx: `sudo tail -f /var/log/nginx/error.log`
4. Verifique o firewall: `sudo ufw status`

